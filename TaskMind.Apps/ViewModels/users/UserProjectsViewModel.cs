using System.IO;
using System.Net.Http;
using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserProjectsViewModel : ViewModelBase
{
    private readonly LocalStorage<List<UserPersonalProject>> _storage =
        new("user_personal_projects", AppPath);
    private List<UserPersonalProject> _projects;
    private string _editedTitle = string.Empty;
    private string _editedDescription = string.Empty;
    private string _selectedStatus = "Đang thực hiện";
    private string _statusMessage = string.Empty;
    private Guid? _editingProjectId;
    private bool _isDialogOpen;
    private bool _showDeletedProjects;
    private readonly TaskMindApiClient _apiClient = TaskMindApiClient.Shared;

    public UserProjectsViewModel()
    {
        _projects = _storage.Load() ?? [];
        VisibleProjects = [];
        ProjectStatuses = ["Đang thực hiện", "Tạm dừng", "Hoàn thành", "Đã hủy"];
        LoadProjectsCommand = new AsyncRelayCommand(LoadProjectsAsync);
        CreateProjectCommand = new RelayCommand(_ => OpenCreateDialog());
        EditProjectCommand = new RelayCommand(EditProject);
        SaveProjectCommand = new AsyncRelayCommand(SaveProjectAsync);
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
        SoftDeleteProjectCommand = new RelayCommand(SoftDeleteProject);
        RestoreProjectCommand = new RelayCommand(RestoreProject);
        OpenProjectDetailsCommand = new RelayCommand(OpenProjectDetails);
        RefreshVisibleProjects();
    }

    public ObservableCollection<UserPersonalProject> VisibleProjects { get; }
    public IReadOnlyList<string> ProjectStatuses { get; }
    public AsyncRelayCommand LoadProjectsCommand { get; }
    public RelayCommand CreateProjectCommand { get; }
    public RelayCommand EditProjectCommand { get; }
    public AsyncRelayCommand SaveProjectCommand { get; }
    public RelayCommand CloseDialogCommand { get; }
    public RelayCommand SoftDeleteProjectCommand { get; }
    public RelayCommand RestoreProjectCommand { get; }
    public RelayCommand OpenProjectDetailsCommand { get; }

    public event Action<UserPersonalProject>? ProjectDetailsRequested;

    public bool HasProjects => VisibleProjects.Count > 0;
    public bool HasNoProjects => !HasProjects;
    public string DialogTitle => _editingProjectId.HasValue ? "Chỉnh sửa dự án" : "Tạo dự án";

    public string EditedTitle
    {
        get => _editedTitle;
        set => SetProperty(ref _editedTitle, value);
    }

    public string EditedDescription
    {
        get => _editedDescription;
        set => SetProperty(ref _editedDescription, value);
    }

    public string SelectedStatus
    {
        get => _selectedStatus;
        set => SetProperty(ref _selectedStatus, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool IsDialogOpen
    {
        get => _isDialogOpen;
        private set => SetProperty(ref _isDialogOpen, value);
    }

    public bool ShowDeletedProjects
    {
        get => _showDeletedProjects;
        set
        {
            if (!SetProperty(ref _showDeletedProjects, value))
                return;

            RefreshVisibleProjects();
        }
    }

    private void OpenCreateDialog()
    {
        _editingProjectId = null;
        EditedTitle = string.Empty;
        EditedDescription = string.Empty;
        SelectedStatus = ProjectStatuses[0];
        StatusMessage = string.Empty;
        OnPropertyChanged(nameof(DialogTitle));
        IsDialogOpen = true;
    }

    private void EditProject(object? parameter)
    {
        if (parameter is not UserPersonalProject project || project.IsDeleted)
            throw new ArgumentException("Dự án cần chỉnh sửa không hợp lệ.", nameof(parameter));
        if (!project.IsApiBacked)
        {
            StatusMessage = "Đây là dự án local cũ, chưa được tạo trên TaskMind API. Tạo một project mới để dùng tính năng đồng bộ.";
            return;
        }

        _editingProjectId = project.Id;
        EditedTitle = project.Title;
        EditedDescription = project.Description;
        SelectedStatus = project.Status;
        StatusMessage = string.Empty;
        OnPropertyChanged(nameof(DialogTitle));
        IsDialogOpen = true;
    }

    private async Task SaveProjectAsync()
    {
        var title = EditedTitle.Trim();
        if (title.Length == 0)
        {
            StatusMessage = "Tên dự án không được để trống.";
            return;
        }

        if (!ProjectStatuses.Contains(SelectedStatus, StringComparer.Ordinal))
        {
            StatusMessage = "Vui lòng chọn trạng thái dự án hợp lệ.";
            return;
        }

        var excludedProjectId = _editingProjectId;
        if (_projects.Any(project =>
                project.IsApiBacked &&
                project.Id != excludedProjectId &&
                string.Equals(project.Title.Trim(), title, StringComparison.OrdinalIgnoreCase)))
        {
            StatusMessage = $"Tên dự án “{title}” đã được sử dụng.";
            return;
        }

        var existingProjectForNameCheck = excludedProjectId is Guid currentId
            ? _projects.FirstOrDefault(project => project.Id == currentId)
            : null;
        var isProjectNameChanged = existingProjectForNameCheck is not null &&
                                   !string.Equals(
                                       existingProjectForNameCheck.Title,
                                       title,
                                       StringComparison.Ordinal);
        try
        {
            if (isProjectNameChanged &&
                await GoogleDriveStorage.Shared.IsProjectNameInUseAsync(
                    "users", title, excludedProjectId))
            {
                StatusMessage = $"Tên dự án “{title}” đã được sử dụng trên Google Drive.";
                return;
            }

            if (isProjectNameChanged &&
                existingProjectForNameCheck is { SourceStorageType: "GoogleDrive" })
                await GoogleDriveStorage.Shared.EnsureProjectFolderAsync(
                    "users", existingProjectForNameCheck.Id, title);
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or TaskCanceledException)
        {
            StatusMessage = $"Không thể kiểm tra tên dự án trên Google Drive: {exception.Message}";
            return;
        }

        List<UserPersonalProject> updatedProjects;
        var successMessage = "Đã tạo dự án trên TaskMind API.";
        try
        {
            if (_editingProjectId is Guid projectId)
            {
                var existingProject = _projects.FirstOrDefault(project => project.Id == projectId);
                if (existingProject is null || existingProject.IsDeleted)
                    throw new InvalidOperationException($"Không tìm thấy dự án {projectId} cần chỉnh sửa.");

                await _apiClient.UpdateProjectAsync(
                    projectId,
                    title,
                    EditedDescription.Trim(),
                    ToApiStatus(existingProject.Status),
                    ToApiStatus(SelectedStatus));
                var updatedProject = existingProject with
                {
                    Title = title,
                    Description = EditedDescription.Trim(),
                    Status = SelectedStatus,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                updatedProjects = _projects
                    .Select(project => project.Id == projectId ? updatedProject : project)
                    .ToList();
                successMessage = "Đã cập nhật dự án trên TaskMind API.";
            }
            else
            {
                var createdProjectId = await _apiClient.CreateProjectAsync(title, EditedDescription.Trim());
                if (SelectedStatus != ProjectStatuses[0])
                    await _apiClient.UpdateProjectAsync(
                        createdProjectId,
                        title,
                        EditedDescription.Trim(),
                        "InProgress",
                        ToApiStatus(SelectedStatus));

                var now = DateTimeOffset.UtcNow;
                updatedProjects = [.. _projects, new UserPersonalProject(
                    createdProjectId,
                    title,
                    EditedDescription.Trim(),
                    SelectedStatus,
                    now,
                    now)
                {
                    IsApiBacked = true
                }];
            }
        }
        catch (Exception exception) when (
            exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
                IOException or InvalidOperationException)
        {
            StatusMessage = $"Không thể lưu dự án lên TaskMind API: {exception.Message}";
            return;
        }

        SaveProjects(updatedProjects);
        StatusMessage = successMessage;
        IsDialogOpen = false;
    }

    private async Task LoadProjectsAsync()
    {
        try
        {
            var remoteProjects = await _apiClient.ListMyProjectsAsync();
            var cachedProjects = _projects.ToDictionary(project => project.Id);
            var remoteProjectsFromApi = remoteProjects.Select(remote =>
            {
                cachedProjects.TryGetValue(remote.Id, out var cached);
                return new UserPersonalProject(
                    remote.Id,
                    remote.Title,
                    remote.Description,
                    FromApiStatus(remote.Status),
                    new DateTimeOffset(remote.CreatedAtUtc, TimeSpan.Zero),
                    cached?.UpdatedAt ?? new DateTimeOffset(remote.CreatedAtUtc, TimeSpan.Zero),
                    cached?.IsDeleted ?? false,
                    cached?.DeletedAt)
                {
                    SourceStorageRoot = cached?.SourceStorageRoot,
                    SourceStorageType = cached?.SourceStorageType,
                    IsApiBacked = true,
                    Milestones = cached?.Milestones ?? []
                };
            }).ToList();
            var remoteProjectIds = remoteProjectsFromApi.Select(project => project.Id).ToHashSet();
            var localOnlyProjects = cachedProjects.Values
                .Where(project => !remoteProjectIds.Contains(project.Id))
                .Select(project => project with { IsApiBacked = false });
            _projects = [.. remoteProjectsFromApi, .. localOnlyProjects];
            _storage.Save(_projects);
            RefreshVisibleProjects();
            var localOnlyCount = _projects.Count(project => !project.IsApiBacked);
            StatusMessage = localOnlyCount == 0
                ? $"Đã tải {remoteProjects.Count} dự án từ TaskMind API."
                : $"Đã tải {remoteProjects.Count} dự án từ API; giữ lại {localOnlyCount} dự án local cũ chưa được đồng bộ.";
        }
        catch (Exception exception) when (
            exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
                IOException or InvalidOperationException)
        {
            StatusMessage = $"Không thể tải dự án từ TaskMind API: {exception.Message} Dữ liệu đang hiển thị có thể là bản cache local.";
        }
    }

    private void SoftDeleteProject(object? parameter)
    {
        if (parameter is not UserPersonalProject project ||
            project.IsDeleted ||
            !_projects.Any(item => item.Id == project.Id && !item.IsDeleted))
            throw new ArgumentException("Dự án cần xóa không hợp lệ.", nameof(parameter));

        var now = DateTimeOffset.UtcNow;
        var updatedProjects = _projects
            .Select(item => item.Id == project.Id
                ? item with { IsDeleted = true, DeletedAt = now, UpdatedAt = now }
                : item)
            .ToList();
        SaveProjects(updatedProjects);
        StatusMessage = "Đã ẩn dự án trong danh sách local; API hiện chưa có chức năng xóa mềm dự án.";
    }

    private void RestoreProject(object? parameter)
    {
        if (parameter is not UserPersonalProject project ||
            !project.IsDeleted ||
            !_projects.Any(item => item.Id == project.Id && item.IsDeleted))
            throw new ArgumentException("Dự án cần khôi phục không hợp lệ.", nameof(parameter));

        var now = DateTimeOffset.UtcNow;
        var updatedProjects = _projects
            .Select(item => item.Id == project.Id
                ? item with { IsDeleted = false, DeletedAt = null, UpdatedAt = now }
                : item)
            .ToList();
        SaveProjects(updatedProjects);
        StatusMessage = "Đã khôi phục dự án trong danh sách local.";
    }

    private void OpenProjectDetails(object? parameter)
    {
        if (parameter is not UserPersonalProject project ||
            !_projects.Any(item => item.Id == project.Id))
        {
            throw new ArgumentException("Dự án cần mở chi tiết không hợp lệ.", nameof(parameter));
        }

        if (!project.IsApiBacked)
        {
            StatusMessage = "Dự án local cũ chưa tồn tại trên TaskMind API nên chưa thể đồng bộ metadata. Tạo project mới trên API để sử dụng phiên bản file.";
            return;
        }

        ProjectDetailsRequested?.Invoke(GetProjectDetails(project.Id));
    }

    private void CloseDialog()
    {
        IsDialogOpen = false;
        StatusMessage = string.Empty;
    }

    private void SaveProjects(List<UserPersonalProject> updatedProjects)
    {
        _storage.Save(updatedProjects);
        _projects = updatedProjects;
        RefreshVisibleProjects();
    }

    public void UpdateProjectDetails(UserPersonalProject updatedProject)
    {
        ArgumentNullException.ThrowIfNull(updatedProject);
        if (!_projects.Any(project => project.Id == updatedProject.Id))
            throw new InvalidOperationException($"Không tìm thấy dự án {updatedProject.Id} cần cập nhật.");

        SaveProjects(_projects
            .Select(project => project.Id == updatedProject.Id ? updatedProject : project)
            .ToList());
    }

    public UserPersonalProject GetProjectDetails(Guid projectId) =>
        _projects.SingleOrDefault(project => project.Id == projectId)
        ?? throw new InvalidOperationException($"Không tìm thấy dự án {projectId}.");

    private void RefreshVisibleProjects()
    {
        VisibleProjects.Clear();
        foreach (var project in _projects
                     .Where(project => ShowDeletedProjects || !project.IsDeleted)
                     .OrderByDescending(project => project.UpdatedAt))
        {
            VisibleProjects.Add(project);
        }

        OnPropertyChanged(nameof(HasProjects));
        OnPropertyChanged(nameof(HasNoProjects));
    }

    private static string ToApiStatus(string status) => status switch
    {
        "Đang thực hiện" => "InProgress",
        "Tạm dừng" => "Paused",
        "Hoàn thành" => "Completed",
        "Đã hủy" => "Cancelled",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Trạng thái dự án không hợp lệ.")
    };

    private static string FromApiStatus(string status) => status switch
    {
        "InProgress" => "Đang thực hiện",
        "Paused" => "Tạm dừng",
        "Completed" => "Hoàn thành",
        "Cancelled" => "Đã hủy",
        _ => throw new InvalidOperationException($"API trả về trạng thái dự án không hỗ trợ: {status}")
    };
}
