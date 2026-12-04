using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using Microsoft.Win32;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffProjectDetailsViewModel : ViewModelBase
{
    private StaffProject _project;
    private StaffProjectEnvironmentViewModel? _selectedEnvironment;
    private string _selectedMainTab = "Information";
    private string _milestoneTitle = string.Empty;
    private string _newRequirementTitle = string.Empty;
    private string _newRequirementAssigneeName = string.Empty;
    private string _milestoneDialogMessage = string.Empty;
    private string _progressStatusMessage = string.Empty;
    private int _newRequirementWeight = 1;
    private bool _isMilestoneDialogOpen;
    private bool _isDeleteConfirmationOpen;
    private bool _isEditingMilestone;
    private StaffProjectMilestone? _editingMilestone;
    private StaffProjectMilestone? _pendingDeleteMilestone;

    public StaffProjectDetailsViewModel(StaffProject project, StaffUserContext? currentUser = null)
    {
        ArgumentNullException.ThrowIfNull(project);
        CurrentUser = currentUser ?? new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Quản lý dự án",
            StaffPositionLevel.Manager,
            "Công ty GreenTech");
        if (!Enum.IsDefined(CurrentUser.PositionLevel))
            throw new ArgumentOutOfRangeException(nameof(currentUser), "Cấp bậc nhân sự không được hỗ trợ.");

        _project = project;
        Milestones = new ObservableCollection<StaffProjectMilestone>(project.Milestones);
        RequirementDrafts = [];
        Milestones.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasMilestones));
            OnPropertyChanged(nameof(HasNoMilestones));
            OnPropertyChanged(nameof(MilestoneCount));
        };
        Environments = new ObservableCollection<StaffProjectEnvironmentViewModel>(
            project.Environments.Select(environment =>
                new StaffProjectEnvironmentViewModel(environment, CurrentUser.Name)));
        _selectedEnvironment = Environments.FirstOrDefault();
        _selectedEnvironment?.SetSelected(true);
        SelectMainTabCommand = new RelayCommand(SelectMainTab);
        SelectEnvironmentCommand = new RelayCommand(SelectEnvironment);
        AddMilestoneCommand = new RelayCommand(_ => OpenNewMilestoneDialog());
        EditMilestoneCommand = new RelayCommand(EditMilestone);
        DeleteMilestoneCommand = new RelayCommand(DeleteMilestone);
        AddRequirementCommand = new RelayCommand(_ => AddRequirement());
        RemoveRequirementCommand = new RelayCommand(RemoveRequirement);
        ToggleRequirementCommand = new RelayCommand(ToggleRequirement);
        SaveMilestoneCommand = new RelayCommand(_ => SaveMilestone());
        ConfirmDeleteMilestoneCommand = new RelayCommand(_ => ConfirmDeleteMilestone());
        CancelProgressDialogCommand = new RelayCommand(_ => CancelProgressDialog());
    }

    public StaffProject Project
    {
        get => _project;
        private set
        {
            if (!SetProperty(ref _project, value))
                return;

            OnPropertyChanged(nameof(CanManageProgress));
        }
    }

    public StaffUserContext CurrentUser { get; }
    public ObservableCollection<StaffProjectEnvironmentViewModel> Environments { get; }
    public ObservableCollection<StaffProjectMilestone> Milestones { get; }
    public ObservableCollection<StaffMilestoneRequirementDraftViewModel> RequirementDrafts { get; }
    public IReadOnlyList<int> RequirementWeightOptions { get; } = Enumerable.Range(1, 10).ToArray();
    public IReadOnlyList<string> RequirementAssigneeOptions =>
        Project.Members.Select(member => member.Name).ToArray();
    public bool CanManageProgress =>
        (int)CurrentUser.PositionLevel >= (int)StaffPositionLevel.Manager &&
        Project.Members.Any(member =>
            member.Name == CurrentUser.Name &&
            (member.Role.Contains("Quản lý", StringComparison.OrdinalIgnoreCase) ||
             member.Role.Contains("Trưởng nhóm", StringComparison.OrdinalIgnoreCase) ||
             member.Role is "Project Manager" or "Owner"));
    public bool HasMilestones => Milestones.Count > 0;
    public bool HasNoMilestones => !HasMilestones;
    public int MilestoneCount => Milestones.Count;
    public bool IsEditingMilestone => _isEditingMilestone;
    public bool IsMilestoneDialogOpen
    {
        get => _isMilestoneDialogOpen;
        private set
        {
            if (SetProperty(ref _isMilestoneDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyProgressDialogOpen));
        }
    }
    public bool IsDeleteConfirmationOpen
    {
        get => _isDeleteConfirmationOpen;
        private set
        {
            if (SetProperty(ref _isDeleteConfirmationOpen, value))
                OnPropertyChanged(nameof(IsAnyProgressDialogOpen));
        }
    }
    public bool IsAnyProgressDialogOpen => IsMilestoneDialogOpen || IsDeleteConfirmationOpen;
    public bool HasProgressStatusMessage => !string.IsNullOrWhiteSpace(ProgressStatusMessage);
    public string MilestoneDialogTitle => IsEditingMilestone ? "Cập nhật giai đoạn" : "Thêm giai đoạn";
    public string DeleteMilestoneTitle => _pendingDeleteMilestone?.Title ?? string.Empty;
    public string ProgressPermissionNotice => CanManageProgress
        ? $"Bạn có quyền quản lý tiến độ dự án với vai trò {CurrentUser.PositionTitle}."
        : "Chỉ trưởng nhóm, quản lý dự án hoặc Owner được phân công mới có thể thêm, sửa hoặc xóa giai đoạn.";
    public string ProgressCalculationNotice =>
        "Tiến độ tính theo điểm công sức: điểm của yêu cầu hoàn thành chia cho tổng điểm yêu cầu.";
    public string MilestoneTitle
    {
        get => _milestoneTitle;
        set => SetProperty(ref _milestoneTitle, value);
    }

    public string NewRequirementTitle
    {
        get => _newRequirementTitle;
        set => SetProperty(ref _newRequirementTitle, value);
    }

    public int NewRequirementWeight
    {
        get => _newRequirementWeight;
        set
        {
            if (value is < 1 or > 10)
                throw new ArgumentOutOfRangeException(nameof(value), "Trọng số yêu cầu phải từ 1 đến 10 điểm.");
            SetProperty(ref _newRequirementWeight, value);
        }
    }

    public string NewRequirementAssigneeName
    {
        get => _newRequirementAssigneeName;
        set => SetProperty(ref _newRequirementAssigneeName, value);
    }

    public string MilestoneDialogMessage
    {
        get => _milestoneDialogMessage;
        private set => SetProperty(ref _milestoneDialogMessage, value);
    }

    public string ProgressStatusMessage
    {
        get => _progressStatusMessage;
        private set
        {
            if (SetProperty(ref _progressStatusMessage, value))
                OnPropertyChanged(nameof(HasProgressStatusMessage));
        }
    }

    public StaffProjectEnvironmentViewModel? SelectedEnvironment
    {
        get => _selectedEnvironment;
        set
        {
            if (!SetProperty(ref _selectedEnvironment, value))
                return;

            foreach (var environment in Environments)
                environment.SetSelected(ReferenceEquals(environment, value));
        }
    }

    public string SelectedMainTab
    {
        get => _selectedMainTab;
        private set
        {
            if (SetProperty(ref _selectedMainTab, value))
            {
                OnPropertyChanged(nameof(IsInformationTabSelected));
                OnPropertyChanged(nameof(IsMembersTabSelected));
                OnPropertyChanged(nameof(IsProgressTabSelected));
                OnPropertyChanged(nameof(IsSourceTabSelected));
            }
        }
    }

    public bool IsInformationTabSelected => SelectedMainTab == "Information";
    public bool IsMembersTabSelected => SelectedMainTab == "Members";
    public bool IsProgressTabSelected => SelectedMainTab == "Progress";
    public bool IsSourceTabSelected => SelectedMainTab == "Source";
    public RelayCommand AddMilestoneCommand { get; }
    public RelayCommand EditMilestoneCommand { get; }
    public RelayCommand DeleteMilestoneCommand { get; }
    public RelayCommand AddRequirementCommand { get; }
    public RelayCommand RemoveRequirementCommand { get; }
    public RelayCommand ToggleRequirementCommand { get; }
    public RelayCommand SaveMilestoneCommand { get; }
    public RelayCommand ConfirmDeleteMilestoneCommand { get; }
    public RelayCommand CancelProgressDialogCommand { get; }
    public RelayCommand SelectMainTabCommand { get; }
    public RelayCommand SelectEnvironmentCommand { get; }

    public event Action<StaffProject>? ProjectUpdated;

    public void RefreshMembers(IEnumerable<StaffProjectMember> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        var currentMembers = members.ToArray();
        if (Project.Members.SequenceEqual(currentMembers))
            return;

        Project = Project with { Members = currentMembers };
        OnPropertyChanged(nameof(RequirementAssigneeOptions));
    }

    private void SelectMainTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Information" or "Members" or "Progress" or "Source"))
            throw new ArgumentException("Danh mục chi tiết dự án không hợp lệ.", nameof(parameter));

        SelectedMainTab = tab;
    }

    private void SelectEnvironment(object? parameter)
    {
        if (parameter is not StaffProjectEnvironmentViewModel environment || !Environments.Contains(environment))
            throw new ArgumentException("Môi trường không thuộc dự án hiện tại.", nameof(parameter));

        SelectedEnvironment = environment;
    }

    private void OpenNewMilestoneDialog()
    {
        EnsureCanManageProgress();
        _editingMilestone = null;
        _isEditingMilestone = false;
        OnPropertyChanged(nameof(IsEditingMilestone));
        OnPropertyChanged(nameof(MilestoneDialogTitle));
        MilestoneTitle = string.Empty;
        NewRequirementTitle = string.Empty;
        NewRequirementWeight = 1;
        NewRequirementAssigneeName = Project.Members.FirstOrDefault()?.Name ?? string.Empty;
        MilestoneDialogMessage = string.Empty;
        ResetRequirementDrafts([]);
        IsMilestoneDialogOpen = true;
    }

    private void EditMilestone(object? parameter)
    {
        EnsureCanManageProgress();
        if (parameter is not StaffProjectMilestone milestone || !Milestones.Contains(milestone))
            throw new ArgumentException("Giai đoạn cần cập nhật không hợp lệ.", nameof(parameter));

        _editingMilestone = milestone;
        _isEditingMilestone = true;
        OnPropertyChanged(nameof(IsEditingMilestone));
        OnPropertyChanged(nameof(MilestoneDialogTitle));
        MilestoneTitle = milestone.Title;
        NewRequirementTitle = string.Empty;
        NewRequirementWeight = 1;
        NewRequirementAssigneeName = Project.Members.FirstOrDefault()?.Name ?? string.Empty;
        MilestoneDialogMessage = string.Empty;
        ResetRequirementDrafts(milestone.Requirements);
        IsMilestoneDialogOpen = true;
    }

    private void AddRequirement()
    {
        EnsureCanManageProgress();
        var title = NewRequirementTitle.Trim();
        if (title.Length == 0)
        {
            MilestoneDialogMessage = "Nhập tên chức năng hoặc yêu cầu trước khi thêm.";
            return;
        }
        if (!RequirementAssigneeOptions.Contains(NewRequirementAssigneeName, StringComparer.Ordinal))
        {
            MilestoneDialogMessage = "Chọn một thành viên dự án phụ trách yêu cầu.";
            return;
        }

        RequirementDrafts.Add(new StaffMilestoneRequirementDraftViewModel(
            Guid.NewGuid().ToString("N"),
            title,
            NewRequirementWeight,
            false,
            NewRequirementAssigneeName,
            RequirementWeightOptions,
            RequirementAssigneeOptions));
        NewRequirementTitle = string.Empty;
        MilestoneDialogMessage = string.Empty;
    }

    private void RemoveRequirement(object? parameter)
    {
        EnsureCanManageProgress();
        if (parameter is not StaffMilestoneRequirementDraftViewModel requirement ||
            !RequirementDrafts.Contains(requirement))
            throw new ArgumentException("Yêu cầu cần xóa không hợp lệ.", nameof(parameter));

        RequirementDrafts.Remove(requirement);
    }

    private void SaveMilestone()
    {
        EnsureCanManageProgress();
        var title = MilestoneTitle.Trim();
        if (title.Length == 0)
        {
            MilestoneDialogMessage = "Tên giai đoạn không được để trống.";
            return;
        }

        if (RequirementDrafts.Count == 0)
        {
            MilestoneDialogMessage = "Thêm ít nhất một chức năng hoặc yêu cầu cho giai đoạn.";
            return;
        }

        foreach (var requirement in RequirementDrafts)
        {
            if (string.IsNullOrWhiteSpace(requirement.Title))
            {
                MilestoneDialogMessage = "Tên chức năng hoặc yêu cầu không được để trống.";
                return;
            }
            if (requirement.Weight is < 1 or > 10)
            {
                MilestoneDialogMessage = "Trọng số yêu cầu phải từ 1 đến 10 điểm.";
                return;
            }
            if (!RequirementAssigneeOptions.Contains(requirement.AssigneeName, StringComparer.Ordinal))
            {
                MilestoneDialogMessage = $"Chọn thành viên phụ trách yêu cầu “{requirement.Title}”.";
                return;
            }
        }

        var savedRequirements = RequirementDrafts
            .Select(requirement => new StaffProjectMilestoneRequirement(
                requirement.Id,
                requirement.Title.Trim(),
                requirement.Weight,
                requirement.IsCompleted,
                requirement.AssigneeName))
            .ToArray();
        var milestone = new StaffProjectMilestone(title, $"Cập nhật {DateTime.Now:HH:mm}", savedRequirements);
        if (_editingMilestone is not null)
        {
            var index = Milestones.IndexOf(_editingMilestone);
            if (index < 0)
                throw new InvalidOperationException("Giai đoạn cần cập nhật không còn trong dự án.");
            Milestones[index] = milestone;
        }
        else
        {
            Milestones.Add(milestone);
        }

        UpdateProjectProgress();
        ProgressStatusMessage = $"Đã {(IsEditingMilestone ? "cập nhật" : "thêm")} giai đoạn “{title}” trong bản xem trước.";
        CancelProgressDialog();
    }

    private void ToggleRequirement(object? parameter)
    {
        EnsureCanManageProgress();
        if (parameter is not StaffProjectMilestoneRequirement requirement)
            throw new ArgumentException("Yêu cầu cần cập nhật không hợp lệ.", nameof(parameter));

        var milestoneIndex = -1;
        var requirementIndex = -1;
        for (var index = 0; index < Milestones.Count; index++)
        {
            requirementIndex = Milestones[index].Requirements
                .ToList()
                .FindIndex(item => item.Id == requirement.Id);
            if (requirementIndex >= 0)
            {
                milestoneIndex = index;
                break;
            }
        }

        if (milestoneIndex < 0)
            throw new InvalidOperationException($"Không tìm thấy yêu cầu {requirement.Id}.");

        var milestone = Milestones[milestoneIndex];
        var updatedRequirements = milestone.Requirements.ToArray();
        updatedRequirements[requirementIndex] = requirement with { IsCompleted = !requirement.IsCompleted };
        Milestones[milestoneIndex] = milestone with
        {
            UpdatedAt = $"Cập nhật {DateTime.Now:HH:mm}",
            Requirements = updatedRequirements
        };
        UpdateProjectProgress();
        ProgressStatusMessage = $"Đã {(requirement.IsCompleted ? "đánh dấu chưa hoàn thành" : "hoàn thành")} yêu cầu “{requirement.Title}”.";
    }

    private void DeleteMilestone(object? parameter)
    {
        EnsureCanManageProgress();
        if (parameter is not StaffProjectMilestone milestone || !Milestones.Contains(milestone))
            throw new ArgumentException("Giai đoạn cần xóa không hợp lệ.", nameof(parameter));

        _pendingDeleteMilestone = milestone;
        OnPropertyChanged(nameof(DeleteMilestoneTitle));
        IsDeleteConfirmationOpen = true;
    }

    private void ConfirmDeleteMilestone()
    {
        EnsureCanManageProgress();
        var milestone = _pendingDeleteMilestone ??
                        throw new InvalidOperationException("Chưa chọn giai đoạn cần xóa.");
        var index = Milestones.IndexOf(milestone);
        if (index < 0)
            throw new InvalidOperationException("Giai đoạn cần xóa không còn trong dự án.");

        Milestones.RemoveAt(index);
        UpdateProjectProgress();
        ProgressStatusMessage = $"Đã xóa giai đoạn “{milestone.Title}” trong bản xem trước.";
        CancelProgressDialog();
    }

    private void ResetRequirementDrafts(IReadOnlyList<StaffProjectMilestoneRequirement> requirements)
    {
        RequirementDrafts.Clear();
        foreach (var requirement in requirements)
        {
            RequirementDrafts.Add(new StaffMilestoneRequirementDraftViewModel(
                requirement.Id,
                requirement.Title,
                requirement.Weight,
                requirement.IsCompleted,
                requirement.AssigneeName,
                RequirementWeightOptions,
                RequirementAssigneeOptions));
        }
    }

    private void UpdateProjectProgress()
    {
        var requirements = Milestones.SelectMany(milestone => milestone.Requirements).ToArray();
        var totalWeight = requirements.Sum(requirement => requirement.Weight);
        var completedWeight = requirements
            .Where(requirement => requirement.IsCompleted)
            .Sum(requirement => requirement.Weight);
        var progressPercent = totalWeight == 0
            ? 0
            : (int)Math.Round((double)completedWeight / totalWeight * 100, MidpointRounding.AwayFromZero);
        Project = Project with
        {
            ProgressPercent = progressPercent,
            UpdatedAt = $"Cập nhật {DateTime.Now:HH:mm}",
            Milestones = Milestones.ToArray()
        };
        ProjectUpdated?.Invoke(Project);
    }

    private void EnsureCanManageProgress()
    {
        if (!CanManageProgress)
            throw new UnauthorizedAccessException("Bạn chưa được cấp quyền quản lý tiến độ dự án này.");
    }

    private void CancelProgressDialog()
    {
        IsMilestoneDialogOpen = false;
        IsDeleteConfirmationOpen = false;
        _pendingDeleteMilestone = null;
        _editingMilestone = null;
        _isEditingMilestone = false;
        OnPropertyChanged(nameof(IsEditingMilestone));
        OnPropertyChanged(nameof(MilestoneDialogTitle));
        OnPropertyChanged(nameof(DeleteMilestoneTitle));
        NewRequirementTitle = string.Empty;
        MilestoneDialogMessage = string.Empty;
    }
}

public sealed class StaffMilestoneRequirementDraftViewModel : ViewModelBase
{
    private string _title;
    private int _weight;
    private bool _isCompleted;
    private string _assigneeName;

    public StaffMilestoneRequirementDraftViewModel(
        string id,
        string title,
        int weight,
        bool isCompleted,
        string assigneeName,
        IReadOnlyList<int> weightOptions,
        IReadOnlyList<string> assigneeOptions)
    {
        Id = id;
        _title = title;
        _weight = weight;
        _isCompleted = isCompleted;
        _assigneeName = assigneeName;
        WeightOptions = weightOptions;
        AssigneeOptions = assigneeOptions;
    }

    public string Id { get; }
    public IReadOnlyList<int> WeightOptions { get; }
    public IReadOnlyList<string> AssigneeOptions { get; }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public int Weight
    {
        get => _weight;
        set
        {
            if (value is < 1 or > 10)
                throw new ArgumentOutOfRangeException(nameof(value), "Trọng số yêu cầu phải từ 1 đến 10 điểm.");
            SetProperty(ref _weight, value);
        }
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }

    public string AssigneeName
    {
        get => _assigneeName;
        set => SetProperty(ref _assigneeName, value);
    }
}

public sealed class StaffProjectEnvironmentViewModel : ViewModelBase
{
    private const long MaximumUploadSizeBytes = 1_048_576;
    private readonly string _uploaderName;
    private StaffProjectChange? _selectedChange;
    private StaffProjectHistoryEntry? _selectedHistoryEntry;
    private StaffProjectFileVersion? _selectedUploadedFile;
    private StaffPendingUploadFileViewModel? _selectedPendingUploadFile;
    private string _selectedSourceTab = "Changes";
    private string _sourcePath;
    private string _updateNote = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isSelected;

    public StaffProjectEnvironmentViewModel(StaffProjectEnvironment environment, string uploaderName)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploaderName);
        Environment = environment;
        _uploaderName = uploaderName;
        Changes = new ObservableCollection<StaffProjectChange>(environment.Changes);
        History = new ObservableCollection<StaffProjectHistoryEntry>(environment.History);
        Logs = new ObservableCollection<string>(environment.Logs);
        FileVersions = [];
        PendingUploadFiles = [];
        _sourcePath = environment.SourcePath;
        _selectedChange = Changes.FirstOrDefault();
        _selectedHistoryEntry = History.FirstOrDefault();
        SelectSourceTabCommand = new RelayCommand(SelectSourceTab);
        SaveNoteCommand = new RelayCommand(_ => SaveNote());
        BrowseSourcePathCommand = new RelayCommand(_ => BrowseSourcePath());
        SelectUploadFilesCommand = new RelayCommand(_ => SelectUploadFiles());
        UploadSelectedFileCommand = new RelayCommand(_ => UploadSelectedFile());
        StageLatestFileCommand = new RelayCommand(_ => StageLatestFileForUpdate(), _ => SelectedUploadedFile is not null);
    }

    public StaffProjectEnvironment Environment { get; }
    public ObservableCollection<StaffProjectChange> Changes { get; }
    public ObservableCollection<StaffProjectHistoryEntry> History { get; }
    public ObservableCollection<string> Logs { get; }
    public ObservableCollection<StaffProjectFileVersion> FileVersions { get; }
    public ObservableCollection<StaffPendingUploadFileViewModel> PendingUploadFiles { get; }
    public string Key => Environment.Key;
    public string Title => Environment.Title;
    public string UploaderName => _uploaderName;
    public IEnumerable<StaffProjectFileVersion> LatestFiles =>
        FileVersions.Where(file => !file.IsHidden)
            .OrderByDescending(file => file.UploadedAt)
            .ToArray();
    public bool HasSelectedPendingUploadFile => SelectedPendingUploadFile is not null;
    public bool HasSelectedUploadedFile => SelectedUploadedFile is not null;
    public bool HasNoSelectedFile => !HasSelectedPendingUploadFile && !HasSelectedUploadedFile;

    public string SourcePath
    {
        get => _sourcePath;
        set => SetProperty(ref _sourcePath, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        private set => SetProperty(ref _isSelected, value);
    }

    internal void SetSelected(bool isSelected) => IsSelected = isSelected;
    public IReadOnlyList<StaffProjectDiffLine> SelectedDiffLines =>
        SelectedChange?.DiffLines ?? Array.Empty<StaffProjectDiffLine>();

    public StaffProjectChange? SelectedChange
    {
        get => _selectedChange;
        set
        {
            if (SetProperty(ref _selectedChange, value))
                OnPropertyChanged(nameof(SelectedDiffLines));
        }
    }

    public StaffProjectHistoryEntry? SelectedHistoryEntry
    {
        get => _selectedHistoryEntry;
        set => SetProperty(ref _selectedHistoryEntry, value);
    }

    public string SelectedSourceTab
    {
        get => _selectedSourceTab;
        private set
        {
            if (SetProperty(ref _selectedSourceTab, value))
            {
                OnPropertyChanged(nameof(IsChangesSelected));
                OnPropertyChanged(nameof(IsHistorySelected));
                OnPropertyChanged(nameof(IsLogsSelected));
            }
        }
    }

    public bool IsChangesSelected => SelectedSourceTab == "Changes";
    public bool IsHistorySelected => SelectedSourceTab == "History";
    public bool IsLogsSelected => SelectedSourceTab == "Logs";
    public bool IsFilesSelected => SelectedSourceTab == "Files";

    public StaffPendingUploadFileViewModel? SelectedPendingUploadFile
    {
        get => _selectedPendingUploadFile;
        set
        {
            if (SetProperty(ref _selectedPendingUploadFile, value))
            {
                OnPropertyChanged(nameof(HasSelectedPendingUploadFile));
                OnPropertyChanged(nameof(HasNoSelectedFile));
                if (value is not null)
                    SelectedUploadedFile = null;
            }
        }
    }

    public StaffProjectFileVersion? SelectedUploadedFile
    {
        get => _selectedUploadedFile;
        set
        {
            if (SetProperty(ref _selectedUploadedFile, value))
            {
                OnPropertyChanged(nameof(HasSelectedUploadedFile));
                OnPropertyChanged(nameof(HasNoSelectedFile));
                System.Windows.Input.CommandManager.InvalidateRequerySuggested();
                if (value is not null)
                    SelectedPendingUploadFile = null;
            }
        }
    }

    public string UpdateNote
    {
        get => _updateNote;
        set => SetProperty(ref _updateNote, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public RelayCommand SelectSourceTabCommand { get; }
    public RelayCommand SaveNoteCommand { get; }
    public RelayCommand BrowseSourcePathCommand { get; }
    public RelayCommand SelectUploadFilesCommand { get; }
    public RelayCommand UploadSelectedFileCommand { get; }
    public RelayCommand StageLatestFileCommand { get; }

    private void SelectSourceTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Changes" or "History" or "Logs" or "Files"))
            throw new ArgumentException("Danh mục mã nguồn không hợp lệ.", nameof(parameter));

        SelectedSourceTab = tab;
    }

    private void BrowseSourcePath()
    {
        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn thư mục mã nguồn cho {Title}"
        };
        if (Directory.Exists(SourcePath))
            dialog.InitialDirectory = SourcePath;
        if (dialog.ShowDialog() == true)
            SourcePath = dialog.FolderName;
    }

    private void SelectUploadFiles()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp mã nguồn cần tải lên",
            Multiselect = true,
            Filter = "Tệp mã nguồn và văn bản|*.cs;*.xaml;*.json;*.xml;*.js;*.ts;*.tsx;*.jsx;*.py;*.java;*.go;*.rs;*.sql;*.md;*.txt;*.yml;*.yaml;*.html;*.css|Tất cả tệp (*.*)|*.*"
        };
        if (dialog.ShowDialog() != true)
            return;

        var stagedCount = 0;
        var errors = new List<string>();
        foreach (var filePath in dialog.FileNames)
        {
            try
            {
                var fileInfo = new FileInfo(filePath);
                if (fileInfo.Length > MaximumUploadSizeBytes)
                {
                    errors.Add($"{fileInfo.Name}: vượt quá giới hạn 1 MB.");
                    continue;
                }

                var content = File.ReadAllText(filePath, new UTF8Encoding(false, true));
                var pendingFile = new StaffPendingUploadFileViewModel(
                    filePath,
                    fileInfo.Name,
                    content,
                    $"Tải lên {fileInfo.Name}");
                PendingUploadFiles.Add(pendingFile);
                SelectedPendingUploadFile = pendingFile;
                stagedCount++;
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or DecoderFallbackException)
            {
                errors.Add($"{Path.GetFileName(filePath)}: {exception.Message}");
            }
        }

        if (errors.Count == 0)
        {
            StatusMessage = $"Đã thêm {stagedCount} tệp vào danh sách chờ tải lên.";
            return;
        }

        StatusMessage = stagedCount == 0
            ? $"Không thể thêm tệp: {string.Join(" ", errors)}"
            : $"Đã thêm {stagedCount} tệp; một số tệp không thể đọc: {string.Join(" ", errors)}";
    }

    private void StageLatestFileForUpdate()
    {
        if (SelectedUploadedFile is not { } latestFile)
            throw new InvalidOperationException("Chưa chọn tệp đã tải lên để tạo phiên bản mới.");

        var pendingFile = new StaffPendingUploadFileViewModel(
            latestFile.TargetPath,
            latestFile.FileName,
            latestFile.Content,
            $"Cập nhật nội dung {latestFile.FileName}",
            latestFile.TargetPath);
        PendingUploadFiles.Add(pendingFile);
        SelectedPendingUploadFile = pendingFile;
        StatusMessage = $"Đã tạo bản nháp mới từ {latestFile.FileName}; chỉnh sửa nội dung rồi tải lên để tạo phiên bản tiếp theo.";
    }

    private void UploadSelectedFile()
    {
        if (SelectedPendingUploadFile is not { } pendingFile)
        {
            StatusMessage = "Vui lòng chọn một tệp trong danh sách chờ tải lên.";
            return;
        }
        if (string.IsNullOrWhiteSpace(SourcePath))
        {
            StatusMessage = "Vui lòng chọn hoặc nhập đường dẫn mã nguồn trước khi tải tệp.";
            return;
        }

        string targetPath;
        try
        {
            targetPath = NormalizeTargetPath(pendingFile.TargetPath);
        }
        catch (ArgumentException exception)
        {
            StatusMessage = exception.Message;
            return;
        }

        if (Encoding.UTF8.GetByteCount(pendingFile.Content) > MaximumUploadSizeBytes)
        {
            StatusMessage = "Nội dung sau khi chỉnh sửa vượt quá giới hạn 1 MB.";
            return;
        }

        var previousVersions = FileVersions
            .Where(file => string.Equals(file.TargetPath, targetPath, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var previousLatestFile = previousVersions.FirstOrDefault(file => !file.IsHidden);
        var nextVersion = previousVersions
            .Select(file => int.TryParse(file.Version.TrimStart('v'), out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        for (var index = 0; index < FileVersions.Count; index++)
        {
            if (string.Equals(FileVersions[index].TargetPath, targetPath, StringComparison.OrdinalIgnoreCase))
                FileVersions[index] = FileVersions[index] with { IsHidden = true };
        }

        var fileName = Path.GetFileName(targetPath);
        var uploadedAt = DateTime.Now;
        var description = string.IsNullOrWhiteSpace(pendingFile.Description)
            ? $"Tải lên {fileName}"
            : pendingFile.Description.Trim();
        var version = new StaffProjectFileVersion(
            fileName,
            targetPath,
            $"v{nextVersion}",
            UploaderName,
            description,
            uploadedAt,
            pendingFile.Content,
            false);
        FileVersions.Insert(0, version);
        OnPropertyChanged(nameof(LatestFiles));
        SelectedUploadedFile = version;

        var diffLines = CreateDiffLines(previousLatestFile?.Content, pendingFile.Content);
        Changes.Insert(0, new(
            targetPath,
            previousLatestFile is null ? "Added" : "Modified",
            diffLines.Count(line => line.Kind == "addition"),
            diffLines.Count(line => line.Kind == "deletion"),
            diffLines));
        SelectedChange = Changes[0];

        var uploadNote = $"{UploaderName} tải lên {fileName} · {version.Version} · {description}";
        History.Insert(0, new(UploaderName, uploadNote, $"{uploadedAt:HH:mm} hôm nay", 1));
        Logs.Insert(0, $"[{uploadedAt:HH:mm:ss}] [UPLOAD] {targetPath} | {version.Version} | {UploaderName} | {description}");

        var pendingIndex = PendingUploadFiles.IndexOf(pendingFile);
        PendingUploadFiles.RemoveAt(pendingIndex);
        SelectedPendingUploadFile = PendingUploadFiles.Count == 0
            ? null
            : PendingUploadFiles[Math.Min(pendingIndex, PendingUploadFiles.Count - 1)];
        StatusMessage = $"Đã tải {fileName} ({version.Version}) lên bản xem trước. Phiên bản cũ được ẩn, không bị ghi đè.";
    }

    private void SaveNote()
    {
        var note = UpdateNote.Trim();
        if (note.Length == 0)
        {
            StatusMessage = "Vui lòng nhập ghi chú cập nhật.";
            return;
        }

        var timestamp = DateTime.Now;
        History.Insert(0, new("Bạn", note, $"{timestamp:HH:mm} hôm nay", 0));
        Logs.Insert(0, $"[{timestamp:HH:mm:ss}] [INFO] {note}");
        SelectedHistoryEntry = History[0];
        SelectedSourceTab = "History";
        UpdateNote = string.Empty;
        StatusMessage = "Đã lưu riêng vào lịch sử và log của môi trường này trong phiên xem trước.";
    }

    private static IReadOnlyList<StaffProjectDiffLine> CreateDiffLines(string? previousContent, string currentContent)
    {
        var previousLines = string.IsNullOrEmpty(previousContent)
            ? Array.Empty<string>()
            : previousContent.Split('\n');
        var currentLines = string.IsNullOrEmpty(currentContent)
            ? Array.Empty<string>()
            : currentContent.Split('\n');
        var diffLines = new List<StaffProjectDiffLine>();

        for (var index = 0; index < Math.Max(previousLines.Length, currentLines.Length); index++)
        {
            var oldLine = index < previousLines.Length ? previousLines[index].TrimEnd('\r') : null;
            var newLine = index < currentLines.Length ? currentLines[index].TrimEnd('\r') : null;
            if (string.Equals(oldLine, newLine, StringComparison.Ordinal))
            {
                if (oldLine is not null)
                    diffLines.Add(new("context", (index + 1).ToString(), (index + 1).ToString(), oldLine));
                continue;
            }

            if (oldLine is not null)
                diffLines.Add(new("deletion", (index + 1).ToString(), string.Empty, oldLine));
            if (newLine is not null)
                diffLines.Add(new("addition", string.Empty, (index + 1).ToString(), newLine));
        }

        return diffLines;
    }

    private static string NormalizeTargetPath(string targetPath)
    {
        var normalizedPath = targetPath.Trim().Replace('\\', '/');
        if (normalizedPath.Length == 0 ||
            Path.IsPathRooted(normalizedPath) ||
            normalizedPath.Split('/').Any(segment => segment is "" or "." or ".."))
            throw new ArgumentException("Đường dẫn tệp phải là đường dẫn tương đối hợp lệ bên trong mã nguồn.");

        return normalizedPath;
    }
}

public sealed class StaffPendingUploadFileViewModel : ViewModelBase
{
    private string _targetPath;
    private string _content;
    private string _description;

    public StaffPendingUploadFileViewModel(
        string localPath,
        string fileName,
        string content,
        string description,
        string? targetPath = null)
    {
        LocalPath = localPath;
        FileName = fileName;
        _content = content;
        _description = description;
        _targetPath = targetPath ?? fileName;
    }

    public string LocalPath { get; }
    public string FileName { get; }

    public string TargetPath
    {
        get => _targetPath;
        set => SetProperty(ref _targetPath, value);
    }

    public string Content
    {
        get => _content;
        set => SetProperty(ref _content, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }
}
