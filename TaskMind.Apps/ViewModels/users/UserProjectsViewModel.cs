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
    private readonly HashSet<Guid> _apiProjectIds = [];
    private string _dataNotice = "Đang tải dự án từ API...";

    public UserProjectsViewModel()
    {
        _projects = _storage.Load() ?? [];
        foreach (var project in _projects.Where(project => !project.IsDeleted))
            UserConversationStore.SyncProjectConversation(project);
        VisibleProjects = [];
        ProjectStatuses = ["Đang thực hiện", "Tạm dừng", "Hoàn thành", "Đã hủy"];
        CreateProjectCommand = new RelayCommand(_ => OpenCreateDialog());
        EditProjectCommand = new RelayCommand(EditProject);
        SaveProjectCommand = new AsyncRelayCommand(SaveProjectAsync);
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
        SoftDeleteProjectCommand = new RelayCommand(SoftDeleteProject);
        RestoreProjectCommand = new RelayCommand(RestoreProject);
        OpenProjectDetailsCommand = new RelayCommand(OpenProjectDetails);
        RefreshVisibleProjects();
        _ = LoadApiProjectsAsync();
    }

    public ObservableCollection<UserPersonalProject> VisibleProjects { get; }
    public IReadOnlyList<string> ProjectStatuses { get; }
    public RelayCommand CreateProjectCommand { get; }
    public RelayCommand EditProjectCommand { get; }
    public AsyncRelayCommand SaveProjectCommand { get; }
    public RelayCommand CloseDialogCommand { get; }
    public RelayCommand SoftDeleteProjectCommand { get; }
    public RelayCommand RestoreProjectCommand { get; }
    public RelayCommand OpenProjectDetailsCommand { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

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
            if ((excludedProjectId is null || isProjectNameChanged) &&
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

        var now = DateTimeOffset.UtcNow;
        List<UserPersonalProject> updatedProjects;
        Guid projectIdForConversation;
        var successMessage = "Đã tạo dự án. Mở Chi tiết để chọn thư mục mã nguồn và khởi tạo Drive.";
        if (_editingProjectId is Guid projectId)
        {
            var existingProject = _projects.FirstOrDefault(project => project.Id == projectId);
            if (existingProject is null || existingProject.IsDeleted)
                throw new InvalidOperationException($"Không tìm thấy dự án {projectId} cần chỉnh sửa.");

            if (_apiProjectIds.Contains(projectId))
            {
                try
                {
                    var update = await ApiServices.Shared.PatchAsync<ProjectResponse>(
                        $"projects/{projectId:D}",
                        new { name = title, description = EditedDescription.Trim(), visibility = "OpenSource", courseId = (Guid?)null });
                    if (!update.Succeeded || update.Data is null)
                    {
                        StatusMessage = update.Message;
                        return;
                    }

                    var statusResponse = await UpdateApiStatusAsync(projectId, existingProject.Status, SelectedStatus);
                    if (!statusResponse.Succeeded)
                    {
                        StatusMessage = statusResponse.Message;
                        return;
                    }
                }
                catch (HttpRequestException exception)
                {
                    StatusMessage = exception.Message;
                    return;
                }
                catch (TaskCanceledException)
                {
                    StatusMessage = "Yêu cầu cập nhật dự án đã hết thời gian chờ.";
                    return;
                }
            }

            var updatedProject = existingProject with
            {
                Title = title,
                Description = EditedDescription.Trim(),
                Status = SelectedStatus,
                UpdatedAt = now
            };
            updatedProjects = _projects
                .Select(project => project.Id == projectId ? updatedProject : project)
                .ToList();
            projectIdForConversation = projectId;
            successMessage = "Đã cập nhật dự án.";
        }
        else
        {
            ApiServices.ApiEnvelope<ProjectResponse> response;
            try
            {
                response = await ApiServices.Shared.PostAsync<ProjectResponse>(
                    "projects",
                    new { name = title, description = EditedDescription.Trim(), visibility = "OpenSource", courseId = (Guid?)null });
            }
            catch (HttpRequestException exception)
            {
                StatusMessage = exception.Message;
                return;
            }
            catch (TaskCanceledException)
            {
                StatusMessage = "Yêu cầu tạo dự án đã hết thời gian chờ.";
                return;
            }
            if (!response.Succeeded || response.Data is null)
            {
                StatusMessage = response.Message;
                return;
            }

            var newProject = new UserPersonalProject(
                response.Data.Id,
                title,
                EditedDescription.Trim(),
                MapStatus(response.Data.Status),
                now,
                now);
            if (MapApiStatus(SelectedStatus) != MapApiStatus(newProject.Status))
            {
                var statusResponse = await UpdateApiStatusAsync(
                    newProject.Id, newProject.Status, SelectedStatus);
                if (statusResponse.Succeeded)
                    newProject = newProject with { Status = SelectedStatus };
                else
                    successMessage = $"{response.Message} {statusResponse.Message}";
            }
            _apiProjectIds.Add(newProject.Id);
            updatedProjects = [.. _projects, newProject];
            projectIdForConversation = newProject.Id;
            successMessage = response.Message;
        }

        SaveProjects(updatedProjects);
        UserConversationStore.SyncProjectConversation(
            updatedProjects.Single(project => project.Id == projectIdForConversation));
        StatusMessage = successMessage;
        IsDialogOpen = false;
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
        StatusMessage = "Đã chuyển dự án vào danh sách đã xóa.";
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
        StatusMessage = "Đã khôi phục dự án.";
    }

    private void OpenProjectDetails(object? parameter)
    {
        if (parameter is not UserPersonalProject project ||
            !_projects.Any(item => item.Id == project.Id))
        {
            throw new ArgumentException("Dự án cần mở chi tiết không hợp lệ.", nameof(parameter));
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

    private async Task LoadApiProjectsAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<ProjectPage>("projects?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            var localById = _projects.ToDictionary(project => project.Id);
            var remoteProjects = response.Data.Items.Select(project =>
            {
                _apiProjectIds.Add(project.Id);
                if (localById.TryGetValue(project.Id, out var saved))
                {
                    return saved with
                    {
                        Title = project.Name,
                        Description = project.Description,
                        Status = MapStatus(project.Status),
                        UpdatedAt = project.UpdatedAt
                    };
                }

                return new UserPersonalProject(
                    project.Id,
                    project.Name,
                    project.Description,
                    MapStatus(project.Status),
                    project.UpdatedAt,
                    project.UpdatedAt);
            }).ToArray();
            var remoteIds = remoteProjects.Select(project => project.Id).ToHashSet();
            var localOnlyProjects = _projects.Where(project => !remoteIds.Contains(project.Id));
            _projects = remoteProjects.Concat(localOnlyProjects).ToList();
            _storage.Save(_projects);
            foreach (var project in _projects.Where(project => !project.IsDeleted))
                UserConversationStore.SyncProjectConversation(project);
            RefreshVisibleProjects();
            DataNotice = "Dự án được tải từ API. API không trả ngày tạo; xóa mềm/khôi phục và dữ liệu nguồn/tệp vẫn là cục bộ.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải dự án đã hết thời gian chờ.";
        }
    }

    private async Task<ApiServices.ApiEnvelope<OperationResponse>> UpdateApiStatusAsync(
        Guid projectId, string oldStatus, string newStatus)
    {
        if (oldStatus == newStatus)
            return new(true, "success", "Không thay đổi trạng thái.", new OperationResponse(projectId, "success", ""));

        var oldApiStatus = MapApiStatus(oldStatus);
        var newApiStatus = MapApiStatus(newStatus);
        if (oldApiStatus == "Cancelled" && newApiStatus != "Cancelled")
            return new(false, "unsupported", "API không có thao tác khôi phục dự án đã hủy.", null);

        var action = newApiStatus switch
        {
            "InProgress" when oldApiStatus == "Paused" => "resume",
            "InProgress" => "resume",
            "Paused" => "pause",
            "Completed" => "complete",
            "Cancelled" => "cancel",
            _ => null
        };
        if (action is null)
            return new(false, "unsupported", "API không hỗ trợ trạng thái dự án đã chọn.", null);

        return await ApiServices.Shared.PostAsync<OperationResponse>(
            $"projects/{projectId:D}/{action}",
            action == "cancel" ? new { reason = "Đã hủy từ TaskMind.Apps." } : null);
    }

    private static string MapApiStatus(string status) => status switch
    {
        "Đang thực hiện" => "InProgress",
        "Tạm dừng" => "Paused",
        "Hoàn thành" => "Completed",
        "Đã hủy" => "Cancelled",
        _ => status
    };

    private static string MapStatus(string status) => status switch
    {
        "InProgress" => "Đang thực hiện",
        "Paused" => "Tạm dừng",
        "Completed" => "Hoàn thành",
        "Cancelled" => "Đã hủy",
        _ => status
    };

    public sealed record ProjectPage(
        IReadOnlyList<ProjectResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ProjectResponse(
        Guid Id, string Name, string Description, string Status, string OwnerName, DateTimeOffset UpdatedAt);
    public sealed record OperationResponse(Guid? Id, string Status, string Message);
}
