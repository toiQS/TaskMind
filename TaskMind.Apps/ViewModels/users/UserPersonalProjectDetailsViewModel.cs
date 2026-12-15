using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Win32;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserPersonalProjectDetailsViewModel : ViewModelBase
{
    private UserPersonalProject _project;
    private readonly TaskMindApiClient _apiClient = TaskMindApiClient.Shared;
    private UserProjectEnvironmentViewModel? _selectedEnvironment;
    private string? _storageRoot;
    private string? _storageType;
    private string _selectedTab = "Information";
    private string _sourceSetupStatusMessage = string.Empty;
    private string _milestoneTitle = string.Empty;
    private string _newRequirementTitle = string.Empty;
    private string _milestoneDialogMessage = string.Empty;
    private string _progressStatusMessage = string.Empty;
    private int _newRequirementWeight = 1;
    private bool _isMilestoneDialogOpen;
    private bool _isDeleteConfirmationOpen;
    private bool _isEditingMilestone;
    private UserProjectMilestone? _editingMilestone;
    private UserProjectMilestone? _pendingDeleteMilestone;
    private string _promotionStatusMessage = string.Empty;

    public UserPersonalProjectDetailsViewModel(UserPersonalProject project)
    {
        _project = project ?? throw new ArgumentNullException(nameof(project));
        _storageRoot = project.SourceStorageRoot;
        _storageType = project.SourceStorageType ??
                       (string.IsNullOrWhiteSpace(_storageRoot) ? null : "Local");
        Environments =
        [
            CreateEnvironment("dev", "Dev"),
            CreateEnvironment("test", "Test"),
            CreateEnvironment("prod", "Production")
        ];
        foreach (var environment in Environments)
            environment.PropertyChanged += OnEnvironmentPropertyChanged;
        Milestones = new ObservableCollection<UserProjectMilestone>(project.Milestones);
        RequirementDrafts = [];
        Milestones.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasMilestones));
            OnPropertyChanged(nameof(HasNoMilestones));
            OnPropertyChanged(nameof(MilestoneCount));
        };
        _selectedEnvironment = Environments[0];
        _selectedEnvironment.SetSelected(true);
        SelectTabCommand = new RelayCommand(SelectTab);
        SelectEnvironmentCommand = new RelayCommand(SelectEnvironment);
        PromoteSelectedFileCommand = new AsyncRelayCommand(PromoteSelectedFileAsync, () => CanPromoteSelectedFile);
        AddMilestoneCommand = new RelayCommand(_ => OpenNewMilestoneDialog());
        EditMilestoneCommand = new RelayCommand(EditMilestone);
        DeleteMilestoneCommand = new RelayCommand(DeleteMilestone);
        AddRequirementCommand = new RelayCommand(_ => AddRequirement());
        RemoveRequirementCommand = new RelayCommand(RemoveRequirement);
        ToggleRequirementCommand = new RelayCommand(ToggleRequirement);
        SaveMilestoneCommand = new RelayCommand(_ => SaveMilestone());
        ConfirmDeleteMilestoneCommand = new RelayCommand(_ => ConfirmDeleteMilestone());
        CancelProgressDialogCommand = new RelayCommand(_ => CancelProgressDialog());
        ChooseLocalStorageCommand = new AsyncRelayCommand(ChooseLocalStorageAsync);
        CloneSourceCommand = new AsyncRelayCommand(CloneSourceAsync);
        ConnectGoogleDriveCommand = new AsyncRelayCommand(ConnectGoogleDriveAsync);
    }

    public UserPersonalProject Project
    {
        get => _project;
        private set => SetProperty(ref _project, value);
    }

    public ObservableCollection<UserProjectEnvironmentViewModel> Environments { get; }
    public ObservableCollection<UserProjectMilestone> Milestones { get; }
    public ObservableCollection<UserProjectRequirementDraftViewModel> RequirementDrafts { get; }
    public IReadOnlyList<int> RequirementWeightOptions { get; } = Enumerable.Range(1, 10).ToArray();
    public RelayCommand SelectTabCommand { get; }
    public RelayCommand SelectEnvironmentCommand { get; }
    public AsyncRelayCommand PromoteSelectedFileCommand { get; }
    public RelayCommand AddMilestoneCommand { get; }
    public RelayCommand EditMilestoneCommand { get; }
    public RelayCommand DeleteMilestoneCommand { get; }
    public RelayCommand AddRequirementCommand { get; }
    public RelayCommand RemoveRequirementCommand { get; }
    public RelayCommand ToggleRequirementCommand { get; }
    public RelayCommand SaveMilestoneCommand { get; }
    public RelayCommand ConfirmDeleteMilestoneCommand { get; }
    public RelayCommand CancelProgressDialogCommand { get; }
    public AsyncRelayCommand ChooseLocalStorageCommand { get; }
    public AsyncRelayCommand CloneSourceCommand { get; }
    public AsyncRelayCommand ConnectGoogleDriveCommand { get; }

    public event Action<UserPersonalProject>? ProjectUpdated;

    public async Task InitializeAsync()
    {
        if (!IsStorageConfigured)
            return;

        try
        {
            await EnsureProjectRepositoryAsync();
            foreach (var environment in Environments)
                await environment.SyncStoredFileVersionsAsync();
        }
        catch (Exception exception) when (
            exception is TaskMindApiException or Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or JsonException or TaskCanceledException)
        {
            SourceSetupStatusMessage = $"Không thể đồng bộ metadata với TaskMind API: {exception.Message}";
        }
    }

    private async Task EnsureProjectRepositoryAsync()
    {
        var storageProvider = _storageType;
        if (storageProvider is not ("GoogleDrive" or "Local"))
            throw new InvalidOperationException("Chưa cấu hình nơi lưu trữ cho dự án.");

        var storageRootRef = storageProvider switch
        {
            "GoogleDrive" => await new GoogleDriveProjectFileStorage(
                "users", Project.Id, "dev", projectName: Project.Title)
                .GetEnvironmentFolderIdAsync(),
            "Local" when !string.IsNullOrWhiteSpace(_storageRoot) =>
                Path.GetFullPath(_storageRoot),
            _ => throw new InvalidOperationException("Chưa cấu hình nơi lưu trữ cho dự án.")
        };
        await _apiClient.EnsureProjectRepositoryAsync(
            Project.Id,
            storageProvider,
            storageRootRef);
    }

    public UserProjectEnvironmentViewModel? SelectedEnvironment
    {
        get => _selectedEnvironment;
        set
        {
            if (!SetProperty(ref _selectedEnvironment, value))
                return;

            foreach (var environment in Environments)
                environment.SetSelected(ReferenceEquals(environment, value));
            OnPropertyChanged(nameof(IsSelectedEnvironment));
            OnPropertyChanged(nameof(SelectedEnvironmentTitle));
            OnPropertyChanged(nameof(HasPromotionTarget));
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
            OnPropertyChanged(nameof(PromotionButtonLabel));
            PromotionStatusMessage = string.Empty;
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsInformationTabSelected => _selectedTab == "Information";
    public bool IsProgressTabSelected => _selectedTab == "Progress";
    public bool IsSourceTabSelected => _selectedTab == "Source";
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
    public string ProgressCalculationNotice =>
        "Tiến độ tính theo điểm công sức: điểm của yêu cầu hoàn thành chia cho tổng điểm yêu cầu.";
    public bool CanPromoteSelectedFile =>
        IsStorageConfigured &&
        SelectedEnvironment?.SelectedUploadedFile is not null &&
        GetNextEnvironment(SelectedEnvironment) is { IsStorageConfigured: true };
    public bool HasPromotionTarget => GetNextEnvironment(SelectedEnvironment) is not null;
    public string PromotionButtonLabel =>
        GetNextEnvironment(SelectedEnvironment) is { } nextEnvironment
            ? $"Đẩy lên {nextEnvironment.Title}"
            : "Không có môi trường kế tiếp";
    public bool HasPromotionStatusMessage => !string.IsNullOrWhiteSpace(PromotionStatusMessage);
    public string PromotionStatusMessage
    {
        get => _promotionStatusMessage;
        private set
        {
            if (SetProperty(ref _promotionStatusMessage, value))
                OnPropertyChanged(nameof(HasPromotionStatusMessage));
        }
    }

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

    public bool IsSelectedEnvironment => SelectedEnvironment is not null;
    public string SelectedEnvironmentTitle => SelectedEnvironment?.Title ?? string.Empty;
    public bool IsStorageConfigured => _storageType is "Local" or "GoogleDrive";
    public bool IsStorageNotConfigured => !IsStorageConfigured;
    public bool HasSourceSetupStatusMessage => !string.IsNullOrWhiteSpace(_sourceSetupStatusMessage);
    public string StorageDisplayAddress => _storageType switch
    {
        "GoogleDrive" => "Google Drive · thư mục dùng chung TaskMind",
        "Local" => _storageRoot ?? "Chưa chọn thư mục lưu trữ",
        _ => "Chưa chọn nơi lưu trữ"
    };

    public string SourceSetupStatusMessage
    {
        get => _sourceSetupStatusMessage;
        private set
        {
            if (SetProperty(ref _sourceSetupStatusMessage, value))
                OnPropertyChanged(nameof(HasSourceSetupStatusMessage));
        }
    }

    private UserProjectEnvironmentViewModel CreateEnvironment(string key, string title)
    {
        var environment = new UserProjectEnvironment(key, title, string.Empty, [], [], []);
        var viewModel = new UserProjectEnvironmentViewModel(
            environment,
            "Bạn",
            Project.Id,
            Project.Title,
            _storageType,
            _storageRoot);
        return viewModel;
    }

    private void SelectTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Information" or "Progress" or "Source"))
            throw new ArgumentException("Danh mục chi tiết dự án không hợp lệ.", nameof(parameter));

        if (_selectedTab == tab)
            return;

        _selectedTab = tab;
        OnPropertyChanged(nameof(IsInformationTabSelected));
        OnPropertyChanged(nameof(IsProgressTabSelected));
        OnPropertyChanged(nameof(IsSourceTabSelected));
    }

    private void SelectEnvironment(object? parameter)
    {
        if (parameter is not UserProjectEnvironmentViewModel environment ||
            !Environments.Contains(environment))
        {
            throw new ArgumentException("Môi trường không thuộc dự án hiện tại.", nameof(parameter));
        }

        SelectedEnvironment = environment;
    }

    private void OnEnvironmentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(UserProjectEnvironmentViewModel.SelectedUploadedFile) or
            nameof(UserProjectEnvironmentViewModel.HasSelectedUploadedFile)))
        {
            return;
        }

        OnPropertyChanged(nameof(CanPromoteSelectedFile));
        OnPropertyChanged(nameof(HasPromotionTarget));
        OnPropertyChanged(nameof(PromotionButtonLabel));
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    private async Task PromoteSelectedFileAsync()
    {
        var sourceEnvironment = SelectedEnvironment ??
                                throw new InvalidOperationException("Chưa chọn môi trường nguồn.");
        var sourceFile = sourceEnvironment.SelectedUploadedFile ??
                         throw new InvalidOperationException("Chưa chọn file cần đẩy lên môi trường kế tiếp.");
        var targetEnvironment = GetNextEnvironment(sourceEnvironment) ??
                                throw new InvalidOperationException($"Môi trường {sourceEnvironment.Title} không thể đẩy file lên cấp tiếp theo.");

        var errorMessage = await targetEnvironment.SavePromotedFileAsync(sourceFile, sourceEnvironment.Title);
        PromotionStatusMessage = errorMessage ??
                                 $"Đã đẩy {sourceFile.FileName} từ {sourceEnvironment.Title} lên {targetEnvironment.Title}.";
    }

    private UserProjectEnvironmentViewModel? GetNextEnvironment(UserProjectEnvironmentViewModel? environment) =>
        environment?.Key switch
        {
            "dev" => Environments.FirstOrDefault(item => item.Key == "test"),
            "test" => Environments.FirstOrDefault(item => item.Key == "prod"),
            _ => null
        };

    private void OpenNewMilestoneDialog()
    {
        _editingMilestone = null;
        _isEditingMilestone = false;
        OnPropertyChanged(nameof(IsEditingMilestone));
        OnPropertyChanged(nameof(MilestoneDialogTitle));
        MilestoneTitle = string.Empty;
        NewRequirementTitle = string.Empty;
        NewRequirementWeight = 1;
        MilestoneDialogMessage = string.Empty;
        ResetRequirementDrafts([]);
        IsMilestoneDialogOpen = true;
    }

    private void EditMilestone(object? parameter)
    {
        if (parameter is not UserProjectMilestone milestone || !Milestones.Contains(milestone))
            throw new ArgumentException("Giai đoạn cần cập nhật không hợp lệ.", nameof(parameter));

        _editingMilestone = milestone;
        _isEditingMilestone = true;
        OnPropertyChanged(nameof(IsEditingMilestone));
        OnPropertyChanged(nameof(MilestoneDialogTitle));
        MilestoneTitle = milestone.Title;
        NewRequirementTitle = string.Empty;
        NewRequirementWeight = 1;
        MilestoneDialogMessage = string.Empty;
        ResetRequirementDrafts(milestone.Requirements);
        IsMilestoneDialogOpen = true;
    }

    private void AddRequirement()
    {
        var title = NewRequirementTitle.Trim();
        if (title.Length == 0)
        {
            MilestoneDialogMessage = "Nhập tên chức năng hoặc yêu cầu trước khi thêm.";
            return;
        }

        RequirementDrafts.Add(new(Guid.NewGuid(), title, NewRequirementWeight, false));
        NewRequirementTitle = string.Empty;
        MilestoneDialogMessage = string.Empty;
    }

    private void RemoveRequirement(object? parameter)
    {
        if (parameter is not UserProjectRequirementDraftViewModel requirement ||
            !RequirementDrafts.Contains(requirement))
        {
            throw new ArgumentException("Yêu cầu cần xóa không hợp lệ.", nameof(parameter));
        }

        RequirementDrafts.Remove(requirement);
    }

    private void SaveMilestone()
    {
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
        if (RequirementDrafts.Any(requirement =>
                string.IsNullOrWhiteSpace(requirement.Title) ||
                requirement.Weight is < 1 or > 10))
        {
            MilestoneDialogMessage = "Tên yêu cầu không được để trống và trọng số phải từ 1 đến 10 điểm.";
            return;
        }

        var milestone = new UserProjectMilestone(
            title,
            DateTimeOffset.UtcNow,
            RequirementDrafts.Select(requirement => new UserProjectMilestoneRequirement(
                requirement.Id,
                requirement.Title.Trim(),
                requirement.Weight,
                requirement.IsCompleted)).ToArray());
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
        ProgressStatusMessage = $"Đã {(IsEditingMilestone ? "cập nhật" : "thêm")} giai đoạn “{title}”.";
        CancelProgressDialog();
    }

    private void ToggleRequirement(object? parameter)
    {
        if (parameter is not UserProjectMilestoneRequirement requirement)
            throw new ArgumentException("Yêu cầu cần cập nhật không hợp lệ.", nameof(parameter));

        var milestoneIndex = -1;
        var requirementIndex = -1;
        for (var index = 0; index < Milestones.Count; index++)
        {
            requirementIndex = Milestones[index].Requirements
                .ToList()
                .FindIndex(item => item.Id == requirement.Id);
            if (requirementIndex < 0)
                continue;

            milestoneIndex = index;
            break;
        }

        if (milestoneIndex < 0)
            throw new InvalidOperationException($"Không tìm thấy yêu cầu {requirement.Id}.");

        var milestone = Milestones[milestoneIndex];
        var updatedRequirements = milestone.Requirements.ToArray();
        updatedRequirements[requirementIndex] = requirement with { IsCompleted = !requirement.IsCompleted };
        Milestones[milestoneIndex] = milestone with
        {
            UpdatedAt = DateTimeOffset.UtcNow,
            Requirements = updatedRequirements
        };
        UpdateProjectProgress();
        ProgressStatusMessage = $"Đã {(requirement.IsCompleted ? "đánh dấu chưa hoàn thành" : "hoàn thành")} yêu cầu “{requirement.Title}”.";
    }

    private void DeleteMilestone(object? parameter)
    {
        if (parameter is not UserProjectMilestone milestone || !Milestones.Contains(milestone))
            throw new ArgumentException("Giai đoạn cần xóa không hợp lệ.", nameof(parameter));

        _pendingDeleteMilestone = milestone;
        OnPropertyChanged(nameof(DeleteMilestoneTitle));
        IsDeleteConfirmationOpen = true;
    }

    private void ConfirmDeleteMilestone()
    {
        var milestone = _pendingDeleteMilestone ??
                        throw new InvalidOperationException("Chưa chọn giai đoạn cần xóa.");
        var index = Milestones.IndexOf(milestone);
        if (index < 0)
            throw new InvalidOperationException("Giai đoạn cần xóa không còn trong dự án.");

        Milestones.RemoveAt(index);
        UpdateProjectProgress();
        ProgressStatusMessage = $"Đã xóa giai đoạn “{milestone.Title}”.";
        CancelProgressDialog();
    }

    private void ResetRequirementDrafts(IReadOnlyList<UserProjectMilestoneRequirement> requirements)
    {
        RequirementDrafts.Clear();
        foreach (var requirement in requirements)
        {
            RequirementDrafts.Add(new(
                requirement.Id,
                requirement.Title,
                requirement.Weight,
                requirement.IsCompleted));
        }
    }

    private void UpdateProjectProgress()
    {
        Project = Project with
        {
            Milestones = Milestones.ToArray(),
            UpdatedAt = DateTimeOffset.UtcNow
        };
        ProjectUpdated?.Invoke(Project);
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

    private async Task ChooseLocalStorageAsync()
    {
        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn nơi lưu mã nguồn cho {Project.Title}",
            InitialDirectory = Directory.Exists(_storageRoot) ? _storageRoot : null
        };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FolderName))
            return;

        var storageRoot = Path.GetFullPath(dialog.FolderName);
        try
        {
            await GoogleDriveStorage.Shared.ValidateConnectionAsync();
            if (await GoogleDriveStorage.Shared.IsProjectNameInUseAsync(
                    "users", Project.Title, Project.Id))
            {
                SourceSetupStatusMessage = $"Tên dự án “{Project.Title}” đã được sử dụng trên Google Drive.";
                return;
            }

            var driveRootRef = await new GoogleDriveProjectFileStorage(
                "users", Project.Id, "dev", projectName: Project.Title)
                .GetEnvironmentFolderIdAsync();
            await _apiClient.EnsureProjectRepositoryAsync(
                Project.Id, "GoogleDrive", driveRootRef);

            var environmentDirectoriesExist = Environments.Any(environment =>
                Directory.Exists(Path.Combine(storageRoot, environment.Key)));
            var uploadedCount = 0;
            var skippedFiles = new List<string>();
            foreach (var environment in Environments)
            {
                var storage = new GoogleDriveProjectFileStorage(
                    "users", Project.Id, environment.Key, projectName: Project.Title);
                await storage.GetEnvironmentFolderIdAsync();

                var environmentPath = Path.Combine(storageRoot, environment.Key);
                if (!Directory.Exists(environmentPath) &&
                    !(environment.Key == "dev" && !environmentDirectoriesExist))
                    continue;

                var sourcePath = Directory.Exists(environmentPath) ? environmentPath : storageRoot;
                var result = await storage.ImportLocalDirectoryAsync(sourcePath, "Bạn");
                uploadedCount += result.UploadedFileCount;
                skippedFiles.AddRange(result.SkippedFiles);
            }

            _storageRoot = storageRoot;
            _storageType = "GoogleDrive";
            Project = Project with
            {
                SourceStorageRoot = _storageRoot,
                SourceStorageType = _storageType
            };
            foreach (var environment in Environments)
            {
                environment.ConfigureStorage(Project.Id, _storageType, _storageRoot);
                await environment.EnsureDriveFilesLoadedAsync();
            }

            OnPropertyChanged(nameof(IsStorageConfigured));
            OnPropertyChanged(nameof(IsStorageNotConfigured));
            OnPropertyChanged(nameof(StorageDisplayAddress));
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
            ProjectUpdated?.Invoke(Project);
            SourceSetupStatusMessage = skippedFiles.Count == 0
                ? $"Đã tạo thư mục dự án trên Drive và tải {uploadedCount} tệp mã nguồn lên."
                : $"Đã tải {uploadedCount} tệp lên Drive; bỏ qua {skippedFiles.Count} tệp: {string.Join("; ", skippedFiles.Take(3))}" +
                  (skippedFiles.Count > 3 ? $" và {skippedFiles.Count - 3} tệp khác." : ".");
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or JsonException or TaskCanceledException or TaskMindApiException)
        {
            SourceSetupStatusMessage = $"Không thể khởi tạo mã nguồn trên Google Drive: {exception.Message}";
        }
    }

    private async Task ConnectGoogleDriveAsync()
    {
        try
        {
            await GoogleDriveStorage.Shared.ValidateConnectionAsync();
            var driveRootRef = await new GoogleDriveProjectFileStorage(
                "users", Project.Id, "dev", projectName: Project.Title)
                .GetEnvironmentFolderIdAsync();
            await _apiClient.EnsureProjectRepositoryAsync(
                Project.Id, "GoogleDrive", driveRootRef);
            _storageType = "GoogleDrive";
            Project = Project with
            {
                SourceStorageType = _storageType,
                SourceStorageRoot = _storageRoot
            };
            foreach (var environment in Environments)
            {
                environment.ConfigureStorage(Project.Id, _storageType, _storageRoot);
                await environment.EnsureDriveFilesLoadedAsync();
            }

            OnPropertyChanged(nameof(IsStorageConfigured));
            OnPropertyChanged(nameof(IsStorageNotConfigured));
            OnPropertyChanged(nameof(StorageDisplayAddress));
            OnPropertyChanged(nameof(CanPromoteSelectedFile));
            SourceSetupStatusMessage = "Đã kết nối Google Drive dùng chung cho dự án.";
            ProjectUpdated?.Invoke(Project);
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or TaskCanceledException or TaskMindApiException)
        {
            SourceSetupStatusMessage = $"Không thể kết nối Google Drive: {exception.Message}";
        }
    }

    private async Task CloneSourceAsync()
    {
        if (_storageType != "GoogleDrive")
        {
            SourceSetupStatusMessage = "Hãy kết nối Google Drive trước khi clone mã nguồn.";
            return;
        }
        if (SelectedEnvironment is not { } environment)
        {
            SourceSetupStatusMessage = "Chưa chọn môi trường để clone.";
            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn thư mục clone mã nguồn · {environment.Title}"
        };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FolderName))
            return;

        try
        {
            var count = await environment.CloneFromDriveAsync(dialog.FolderName);
            SourceSetupStatusMessage = $"Đã clone {count} tệp từ Google Drive vào {dialog.FolderName}.";
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or ArgumentException or TaskCanceledException)
        {
            SourceSetupStatusMessage = $"Không thể clone mã nguồn: {exception.Message}";
        }
    }
}
