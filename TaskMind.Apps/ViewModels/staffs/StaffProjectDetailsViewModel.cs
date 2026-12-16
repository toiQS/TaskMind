using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Text;
using TaskMind.Apps.Models.locals;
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
    private string _sourceSetupStatusMessage = string.Empty;
    private string _promotionStatusMessage = string.Empty;
    private int _newRequirementWeight = 1;
    private bool _isMilestoneDialogOpen;
    private bool _isDeleteConfirmationOpen;
    private bool _isEditingMilestone;
    private StaffProjectMilestone? _editingMilestone;
    private StaffProjectMilestone? _pendingDeleteMilestone;
    private string? _storageType;
    private string? _storageRoot;
    private bool _isConfiguringStorage;
    private readonly LocalStorage<List<ProjectStaffLocalModel>> _projectStaffStorage = new("project_staff.json");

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
        if (!project.Members.Any(member =>
                string.Equals(member.Name, CurrentUser.Name, StringComparison.OrdinalIgnoreCase)))
            throw new UnauthorizedAccessException("Chỉ thành viên của dự án mới được truy cập dự án này.");

        var savedStorage = LoadSavedProjectStaff(project);
        _project = RestoreSavedProjectStorage(project, savedStorage);
        _storageType = Project.StorageType;
        _storageRoot = Project.StorageRoot;
        Milestones = new ObservableCollection<StaffProjectMilestone>(Project.Milestones);
        RequirementDrafts = [];
        Milestones.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasMilestones));
            OnPropertyChanged(nameof(HasNoMilestones));
            OnPropertyChanged(nameof(MilestoneCount));
        };
        Environments = new ObservableCollection<StaffProjectEnvironmentViewModel>(
            Project.Environments.Select(environment =>
                new StaffProjectEnvironmentViewModel(
                    environment,
                    CurrentUser.Name,
                    Project.Id,
                    Project.StorageType,
                    Project.StorageRoot,
                    GetSavedEnvironmentPath(savedStorage, environment.Key))));
        foreach (var environment in Environments)
        {
            environment.SourcePathChanged += OnEnvironmentSourcePathChanged;
            environment.PropertyChanged += OnEnvironmentPropertyChanged;
        }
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
        ChooseLocalStorageCommand = new RelayCommand(_ => ChooseLocalStorage());
        CloneSourceCommand = new AsyncRelayCommand(CloneSourceAsync, () => IsStorageConfigured);
        ConnectGoogleDriveCommand = new AsyncRelayCommand(ConnectGoogleDriveAsync);
        PromoteSelectedFileCommand = new AsyncRelayCommand(PromoteSelectedFileAsync, () => CanPromoteSelectedFile);
    }

    public string PromotionStatusMessage
    {
        get => _promotionStatusMessage;
        private set
        {
            if (SetProperty(ref _promotionStatusMessage, value))
                OnPropertyChanged(nameof(HasPromotionStatusMessage));
        }
    }
    public StaffProject Project
    {
        get => _project;
        private set
        {
            if (!SetProperty(ref _project, value))
                return;

            OnPropertyChanged(nameof(CanManageProgress));
            OnPropertyChanged(nameof(CanContributeToProject));
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
        }
    }

    public StaffUserContext CurrentUser { get; }
    public bool CanContributeToProject =>
        Project.Members.Any(member =>
            string.Equals(member.Name, CurrentUser.Name, StringComparison.OrdinalIgnoreCase));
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
    public bool CanPromoteSelectedFile =>
        CanManageProgress &&
        SelectedEnvironment?.SelectedUploadedFile is not null &&
        GetNextEnvironment(SelectedEnvironment) is { IsStorageConfigured: true } target &&
        (target.IsGoogleDriveStorage || !string.IsNullOrWhiteSpace(target.SourcePath));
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
    public bool HasSourceSetupStatusMessage => !string.IsNullOrWhiteSpace(SourceSetupStatusMessage);
    public bool HasPromotionStatusMessage => !string.IsNullOrWhiteSpace(PromotionStatusMessage);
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

    public string SourceSetupStatusMessage
    {
        get => _sourceSetupStatusMessage;
        private set
        {
            if (SetProperty(ref _sourceSetupStatusMessage, value))
                OnPropertyChanged(nameof(HasSourceSetupStatusMessage));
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
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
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
    public bool IsSourceNotCloned => !Project.IsSourceCloned;
    public bool IsStorageConfigured =>
        _storageType is "Local" or "GoogleDrive";
    public bool IsStorageNotConfigured => !IsStorageConfigured;
    public bool IsLocalStorageConfigured => _storageType == "Local";
    public bool IsGoogleDriveStorageConfigured => _storageType == "GoogleDrive";
    public string StorageDisplayAddress => _storageType switch
    {
        "Local" => _storageRoot ?? string.Empty,
        "GoogleDrive" => "Google Drive · thư mục dùng chung TaskMind",
        _ => "Chưa chọn nơi lưu trữ"
    };
    private ProjectStaffLocalModel? LoadSavedProjectStaff(StaffProject project)
    {
        var savedProjects = _projectStaffStorage.Load();
        return savedProjects?.FirstOrDefault(saved => saved.ProjectId == project.Id);
    }

    private static StaffProject RestoreSavedProjectStorage(
        StaffProject project,
        ProjectStaffLocalModel? savedStorage)
    {
        if (savedStorage is null)
            return project;

        var storageRoot = string.IsNullOrWhiteSpace(savedStorage.StorageRoot)
            ? project.StorageRoot
            : savedStorage.StorageRoot;
        var storageType = string.IsNullOrWhiteSpace(savedStorage.StorageType)
            ? string.IsNullOrWhiteSpace(storageRoot) ? project.StorageType : "Local"
            : savedStorage.StorageType;
        var environments = project.Environments
            .Select(environment =>
            {
                var savedPath = GetSavedEnvironmentPath(savedStorage, environment.Key);
                return string.IsNullOrWhiteSpace(savedPath)
                    ? environment
                    : environment with { SourcePath = savedPath };
            })
            .ToArray();

        return project with
        {
            StorageType = storageType,
            StorageRoot = storageRoot,
            Environments = environments
        };
    }

    private static string? GetSavedEnvironmentPath(
        ProjectStaffLocalModel? savedStorage,
        string environmentKey)
    {
        if (savedStorage is null)
            return null;

        var path = environmentKey.ToLowerInvariant() switch
        {
            "dev" or "development" => savedStorage.PathDevEnvironment,
            "test" or "testing" => savedStorage.PathTestEnvironment,
            "prod" or "production" => savedStorage.PathProdEnvironment,
            _ => null
        };
        return string.IsNullOrWhiteSpace(path) ? null : path;
    }

    private void OnEnvironmentSourcePathChanged(object? sender, EventArgs e)
    {
        if (!_isConfiguringStorage)
            SaveProjectStorage();
        OnPropertyChanged(nameof(CanPromoteSelectedFile));
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    private void OnEnvironmentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StaffProjectEnvironmentViewModel.SelectedUploadedFile))
        {
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    private async Task PromoteSelectedFileAsync()
    {
        EnsureCanManageProgress();
        if (SelectedEnvironment?.SelectedUploadedFile is not { } file)
            throw new InvalidOperationException("Chưa chọn phiên bản tệp để đẩy lên môi trường kế tiếp.");
        if (GetNextEnvironment(SelectedEnvironment) is not { } targetEnvironment)
            throw new InvalidOperationException("Môi trường đang chọn không có môi trường kế tiếp.");

        if (await targetEnvironment.SavePromotedFileAsync(file, SelectedEnvironment.Title))
        {
            PromotionStatusMessage =
                $"Đã đẩy {file.FileName} ({file.Version}) từ {SelectedEnvironment.Title} sang {targetEnvironment.Title}.";
        }
        else
        {
            PromotionStatusMessage = targetEnvironment.StatusMessage;
        }
    }

    private StaffProjectEnvironmentViewModel? GetNextEnvironment(StaffProjectEnvironmentViewModel environment)
    {
        var nextKeys = environment.Key.ToLowerInvariant() switch
        {
            "dev" or "development" => new[] { "test", "testing" },
            "test" or "testing" => new[] { "prod", "production" },
            _ => Array.Empty<string>()
        };
        return Environments.FirstOrDefault(candidate =>
            nextKeys.Contains(candidate.Key, StringComparer.OrdinalIgnoreCase));
    }

    private void SaveProjectStorage()
    {
        var savedProjects = _projectStaffStorage.Load() ?? [];
        var savedStorage = new ProjectStaffLocalModel
        {
            ProjectId = Project.Id,
            StorageType = _storageType,
            StorageRoot = _storageRoot,
            PathDevEnvironment = GetEnvironmentPath("dev", "development"),
            PathTestEnvironment = GetEnvironmentPath("test", "testing"),
            PathProdEnvironment = GetEnvironmentPath("prod", "production")
        };

        var existingIndex = savedProjects.FindIndex(saved => saved.ProjectId == Project.Id);
        if (existingIndex < 0)
            savedProjects.Add(savedStorage);
        else
            savedProjects[existingIndex] = savedStorage;

        _projectStaffStorage.Save(savedProjects);
    }

    private string GetEnvironmentPath(params string[] keys) =>
        Environments.FirstOrDefault(environment =>
            keys.Contains(environment.Key, StringComparer.OrdinalIgnoreCase))?.SourcePath ?? string.Empty;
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
    public RelayCommand ChooseLocalStorageCommand { get; }
    public AsyncRelayCommand CloneSourceCommand { get; }
    public AsyncRelayCommand ConnectGoogleDriveCommand { get; }
    public AsyncRelayCommand PromoteSelectedFileCommand { get; }

    public event Action<StaffProject>? ProjectUpdated;

    private void ChooseLocalStorage()
    {
        if (IsStorageConfigured)
            return;

        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn nơi lưu trữ dự án {Project.Title}"
        };
        if (dialog.ShowDialog() != true ||
            string.IsNullOrWhiteSpace(dialog.FolderName))
            return;

        ConfigureStorage("Local", dialog.FolderName.Trim());
    }

    private async Task ConnectGoogleDriveAsync()
    {
        try
        {
            await GoogleDriveStorage.Shared.ValidateConnectionAsync();
            ConfigureStorage("GoogleDrive", null);
            foreach (var environment in Environments)
                await environment.EnsureDriveFilesLoadedAsync();
            SourceSetupStatusMessage = "Đã kết nối Google Drive dùng chung cho dự án.";
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or TaskCanceledException)
        {
            SourceSetupStatusMessage = $"Không thể kết nối Google Drive: {exception.Message}";
        }
    }

    private void ConfigureStorage(string storageType, string? storageRoot)
    {
        _storageType = storageType;
        _storageRoot = storageRoot;
        
        

        Project = Project with
        {
            StorageType = storageType,
            StorageRoot = storageRoot
        };
        _isConfiguringStorage = true;
        try
        {
            foreach (var environment in Environments)
                environment.ConfigureStorage(Project.Id, storageType, storageRoot);
        }
        finally
        {
            _isConfiguringStorage = false;
        }

        foreach (var environment in Environments)
            environment.ReloadStoredFiles();

        OnPropertyChanged(nameof(IsStorageConfigured));
        OnPropertyChanged(nameof(IsStorageNotConfigured));
        OnPropertyChanged(nameof(IsLocalStorageConfigured));
        OnPropertyChanged(nameof(StorageDisplayAddress));

        SaveProjectStorage();

        ProjectUpdated?.Invoke(Project);
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();

    }

    private async Task CloneSourceAsync()
    {
        if (!IsStorageConfigured)
        {
            SourceSetupStatusMessage = "Chọn Local hoặc kết nối Google Drive trước khi clone.";
            return;
        }

        if (SelectedEnvironment is not { } environment)
        {
            SourceSetupStatusMessage = "Chưa chọn môi trường để clone.";
            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn thư mục clone mã nguồn · {environment.Title}",
            InitialDirectory = Directory.Exists(environment.SourcePath) ? environment.SourcePath : null
        };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FolderName))
            return;

        try
        {
            int count;
            if (_storageType == "GoogleDrive")
            {
                count = await environment.CloneFromDriveAsync(dialog.FolderName);
            }
            else
            {
                var versions = new LocalProjectFileStorage(environment.SourcePath).LoadVersions();
                count = await ProjectFileCloneUtility.CloneLatestFilesAsync(versions, dialog.FolderName);
            }

            Project = Project with { IsSourceCloned = true };
            OnPropertyChanged(nameof(IsSourceNotCloned));
            SaveProjectStorage();
            ProjectUpdated?.Invoke(Project);
            SourceSetupStatusMessage = $"Đã clone {count} tệp từ {StorageDisplayAddress} vào {dialog.FolderName}.";
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or IOException or
                UnauthorizedAccessException or InvalidOperationException or ArgumentException or
                System.Text.Json.JsonException or TaskCanceledException)
        {
            SourceSetupStatusMessage = $"Không thể clone mã nguồn: {exception.Message}";
        }
    }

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
            Guid.NewGuid(),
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
        EnsureCanContributeToProject();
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

    private void EnsureCanContributeToProject()
    {
        if (!CanContributeToProject)
            throw new UnauthorizedAccessException("Chỉ thành viên của dự án mới được cập nhật tiến độ.");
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
