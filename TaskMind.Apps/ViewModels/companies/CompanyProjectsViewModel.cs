using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyProjectsViewModel : ViewModelBase
{
    private readonly LocalStorage<List<CompanyProject>> _storage =
        new("company_projects", AppPath);

    private CompanyProject _selectedProject;
    private string _editedTitle = string.Empty;
    private string _editedDescription = string.Empty;
    private string _newProjectTitle = string.Empty;
    private string _newProjectDescription = string.Empty;
    private string _newProjectCategory = string.Empty;
    private string _actionReason = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private string _projectSourceStatusMessage = string.Empty;
    private CompanyProjectStatus? _pendingStatus;
    private bool _isEditDialogOpen;
    private bool _isActionDialogOpen;
    private bool _isCreateDialogOpen;
    private bool _isMembersDialogOpen;
    private string _dataNotice = "Đang tải dự án từ API...";
    private readonly Dictionary<string, Guid> _staffIdsByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(Guid ProjectId, string Name), ProjectMemberResponse> _projectMembers = [];
    private readonly List<StaffResponse> _availableStaff = [];

    public CompanyProjectsViewModel()
    {
        Projects = [];
        _selectedProject = EmptyProject;
        ProjectMemberOptions = [];
        CreateProjectCommand = new RelayCommand(_ => OpenCreateProjectDialog());
        SaveNewProjectCommand = new AsyncRelayCommand(SaveNewProjectAsync);
        ChooseProjectSourceCommand = new AsyncRelayCommand(ChooseProjectSourceAsync);
        OpenProjectMembersCommand = new RelayCommand(_ => OpenProjectMembersDialog());
        SaveProjectMembersCommand = new RelayCommand(_ => SaveProjectMembers());
        OpenEditProjectCommand = new RelayCommand(_ => OpenEditProject());
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
        SaveProjectDetailsCommand = new AsyncRelayCommand(SaveProjectDetailsAsync);
        RequestStatusChangeCommand = new RelayCommand(RequestStatusChange);
        ConfirmStatusChangeCommand = new RelayCommand(_ => ConfirmStatusChange());
        _ = LoadProjectsAsync();
    }

    public ObservableCollection<CompanyProject> Projects { get; }
    public ObservableCollection<ProjectMemberAssignmentOption> ProjectMemberOptions { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasProjectSourceStatusMessage => !string.IsNullOrWhiteSpace(ProjectSourceStatusMessage);
    public bool HasProjects => Projects.Count > 0;
    public bool HasNoProjects => !HasProjects;
    public bool IsAnyDialogOpen => IsEditDialogOpen || IsActionDialogOpen || IsCreateDialogOpen || IsMembersDialogOpen;
    public bool CanEditSelectedProject => IsSelectedProjectEditable;
    public bool CanPauseSelectedProject => SelectedProject.Status == CompanyProjectStatus.InProgress;
    public bool CanResumeSelectedProject => SelectedProject.Status == CompanyProjectStatus.Paused;
    public bool CanCompleteSelectedProject =>
        SelectedProject.Status is CompanyProjectStatus.InProgress or CompanyProjectStatus.Paused;
    public bool CanCancelSelectedProject =>
        SelectedProject.Status is not (CompanyProjectStatus.Completed or CompanyProjectStatus.Cancelled);
    public bool IsSelectedProjectEditable =>
        SelectedProject.Status is not (CompanyProjectStatus.Completed or CompanyProjectStatus.Cancelled);
    public IReadOnlyList<string> ProjectRoles { get; } =
        ["Owner", "Project Manager", "Developer", "Designer", "Tester", "Member"];

    public CompanyProject SelectedProject
    {
        get => _selectedProject;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!SetProperty(ref _selectedProject, value))
                return;

            OnPropertyChanged(nameof(CanEditSelectedProject));
            OnPropertyChanged(nameof(CanPauseSelectedProject));
            OnPropertyChanged(nameof(CanResumeSelectedProject));
            OnPropertyChanged(nameof(CanCompleteSelectedProject));
            OnPropertyChanged(nameof(CanCancelSelectedProject));
            OnPropertyChanged(nameof(IsSelectedProjectEditable));
            ProjectSourceStatusMessage = string.Empty;
        }
    }

    public string NewProjectTitle
    {
        get => _newProjectTitle;
        set => SetProperty(ref _newProjectTitle, value);
    }

    public string NewProjectDescription
    {
        get => _newProjectDescription;
        set => SetProperty(ref _newProjectDescription, value);
    }

    public string NewProjectCategory
    {
        get => _newProjectCategory;
        set => SetProperty(ref _newProjectCategory, value);
    }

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

    public string ActionReason
    {
        get => _actionReason;
        set => SetProperty(ref _actionReason, value);
    }

    public string DialogMessage
    {
        get => _dialogMessage;
        private set => SetProperty(ref _dialogMessage, value);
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

    public string ProjectSourceStatusMessage
    {
        get => _projectSourceStatusMessage;
        private set
        {
            if (SetProperty(ref _projectSourceStatusMessage, value))
                OnPropertyChanged(nameof(HasProjectSourceStatusMessage));
        }
    }

    public bool IsEditDialogOpen
    {
        get => _isEditDialogOpen;
        private set
        {
            if (SetProperty(ref _isEditDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsActionDialogOpen
    {
        get => _isActionDialogOpen;
        private set
        {
            if (SetProperty(ref _isActionDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set
        {
            if (SetProperty(ref _isCreateDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsMembersDialogOpen
    {
        get => _isMembersDialogOpen;
        private set
        {
            if (SetProperty(ref _isMembersDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public string PendingStatusLabel => _pendingStatus switch
    {
        CompanyProjectStatus.Paused => "tạm dừng",
        CompanyProjectStatus.InProgress => "tiếp tục",
        CompanyProjectStatus.Completed => "hoàn thành",
        CompanyProjectStatus.Cancelled => "hủy",
        _ => string.Empty
    };

    public RelayCommand CreateProjectCommand { get; }
    public AsyncRelayCommand SaveNewProjectCommand { get; }
    public AsyncRelayCommand ChooseProjectSourceCommand { get; }
    public RelayCommand OpenProjectMembersCommand { get; }
    public RelayCommand SaveProjectMembersCommand { get; }
    public RelayCommand OpenEditProjectCommand { get; }
    public RelayCommand CloseDialogCommand { get; }
    public AsyncRelayCommand SaveProjectDetailsCommand { get; }
    public RelayCommand RequestStatusChangeCommand { get; }
    public RelayCommand ConfirmStatusChangeCommand { get; }

    private void OpenCreateProjectDialog()
    {
        NewProjectTitle = string.Empty;
        NewProjectDescription = string.Empty;
        NewProjectCategory = string.Empty;
        ProjectMemberOptions.Clear();
        DialogMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private async Task SaveNewProjectAsync()
    {
        var title = NewProjectTitle.Trim();
        if (title.Length == 0)
        {
            DialogMessage = "Tên dự án không được để trống.";
            return;
        }

        if (Projects.Any(project =>
                string.Equals(project.Title.Trim(), title, StringComparison.OrdinalIgnoreCase)))
        {
            DialogMessage = $"Tên dự án “{title}” đã được sử dụng.";
            return;
        }

        var category = NewProjectCategory.Trim();
        if (category.Length == 0)
        {
            DialogMessage = "Vui lòng nhập lĩnh vực dự án.";
            return;
        }

        try
        {
            if (await GoogleDriveStorage.Shared.IsProjectNameInUseAsync("companies", title))
            {
                DialogMessage = $"Tên dự án “{title}” đã được sử dụng trên Google Drive.";
                return;
            }
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or TaskCanceledException)
        {
            DialogMessage = $"Không thể kiểm tra tên dự án trên Google Drive: {exception.Message}";
            return;
        }

        try
        {
            var result = await CompanyApiContext.PostRequiredAsync<ProjectResponse>(
                "projects",
                new { Name = title, Description = NewProjectDescription.Trim(), Visibility = "Company", CourseId = (Guid?)null });
            var project = ToProject(result) with { Category = category };
            Projects.Insert(0, project);
            OnPropertyChanged(nameof(HasProjects));
            OnPropertyChanged(nameof(HasNoProjects));
            PersistProjects();
            SelectedProject = project;
            StatusMessage = $"Đã tạo dự án “{title}”. API chưa lưu lĩnh vực hoặc thành viên; mã nguồn được quản lý cục bộ/Google Drive.";
            DataNotice = "DỮ LIỆU TỪ API · API không lưu lĩnh vực hoặc thành viên khi tạo dự án.";
            CloseDialog();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DialogMessage = exception.Message;
        }
    }

    private async Task ChooseProjectSourceAsync()
    {
        var dialog = new OpenFolderDialog
        {
            Title = $"Chọn thư mục mã nguồn cho {SelectedProject.Title}",
            InitialDirectory = Directory.Exists(SelectedProject.SourceStoragePath)
                ? SelectedProject.SourceStoragePath
                : null
        };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FolderName))
            return;

        var sourcePath = Path.GetFullPath(dialog.FolderName);
        try
        {
            await GoogleDriveStorage.Shared.ValidateConnectionAsync();
            if (await GoogleDriveStorage.Shared.IsProjectNameInUseAsync(
                    "companies", SelectedProject.Title, SelectedProject.Id))
            {
                ProjectSourceStatusMessage =
                    $"Tên dự án “{SelectedProject.Title}” đã được sử dụng trên Google Drive.";
                return;
            }

            var storage = new GoogleDriveProjectFileStorage(
                "companies",
                SelectedProject.Id,
                "source",
                projectName: SelectedProject.Title);
            var result = await storage.ImportLocalDirectoryAsync(sourcePath, "Doanh nghiệp");
            ReplaceSelectedProject(SelectedProject with
            {
                SourceStoragePath = sourcePath,
                SourceStorageType = "GoogleDrive",
                LastUpdated = "Vừa khởi tạo mã nguồn trên Google Drive"
            });
            ProjectSourceStatusMessage = result.SkippedFileCount == 0
                ? $"Đã tạo thư mục dự án trên Drive và tải {result.UploadedFileCount} tệp mã nguồn lên."
                : $"Đã tải {result.UploadedFileCount} tệp lên Drive; bỏ qua {result.SkippedFileCount} tệp: {string.Join("; ", result.SkippedFiles.Take(3))}" +
                  (result.SkippedFileCount > 3 ? $" và {result.SkippedFileCount - 3} tệp khác." : ".");
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or ArgumentException or
                System.Text.Json.JsonException or TaskCanceledException)
        {
            ProjectSourceStatusMessage =
                $"Không thể khởi tạo mã nguồn trên Google Drive: {exception.Message}";
        }
    }

    private void OpenProjectMembersDialog()
    {
        if (!IsSelectedProjectEditable)
            return;

        ResetMemberOptions(SelectedProject.Members);
        DialogMessage = string.Empty;
        IsMembersDialogOpen = true;
    }

    private void SaveProjectMembers()
    {
        if (!IsSelectedProjectEditable)
        {
            DialogMessage = "Không thể thay đổi thành viên của dự án đã kết thúc.";
            return;
        }

        var members = GetSelectedProjectMembers();
        if (members is null)
            return;
        _ = SaveProjectMembersAsync(members);
    }

    private CompanyProjectMember[]? GetSelectedProjectMembers()
    {
        var selectedMembers = ProjectMemberOptions
            .Where(option => option.IsSelected)
            .ToArray();
        if (selectedMembers.Length == 0)
        {
            DialogMessage = "Vui lòng chọn ít nhất một thành viên cho dự án.";
            return null;
        }

        if (selectedMembers.Count(option => option.Role == "Owner") != 1)
        {
            DialogMessage = "Mỗi dự án phải có đúng một Owner.";
            return null;
        }

        return selectedMembers
            .Select(option => new CompanyProjectMember(option.Name, option.Role))
            .ToArray();
    }

    private void ResetMemberOptions(IReadOnlyList<CompanyProjectMember> assignedMembers)
    {
        ProjectMemberOptions.Clear();
        foreach (var member in _availableStaff)
        {
            var assignment = assignedMembers.FirstOrDefault(item =>
                string.Equals(item.Name, member.DisplayName, StringComparison.OrdinalIgnoreCase));
            ProjectMemberOptions.Add(new ProjectMemberAssignmentOption(
                member.DisplayName,
                member.DepartmentRole ?? member.MemberType,
                ProjectRoles,
                assignment is not null,
                assignment?.Role ?? "Member"));
        }
    }

    private void OpenEditProject()
    {
        if (!IsSelectedProjectEditable)
            return;

        EditedTitle = SelectedProject.Title;
        EditedDescription = SelectedProject.Description;
        DialogMessage = string.Empty;
        IsEditDialogOpen = true;
    }

    private async Task SaveProjectDetailsAsync()
    {
        var title = EditedTitle.Trim();
        if (title.Length == 0)
        {
            DialogMessage = "Tên dự án không được để trống.";
            return;
        }
        if (!IsSelectedProjectEditable)
        {
            DialogMessage = "Không thể cập nhật dự án đã kết thúc.";
            return;
        }

        if (Projects.Any(project =>
                project.Id != SelectedProject.Id &&
                string.Equals(project.Title.Trim(), title, StringComparison.OrdinalIgnoreCase)))
        {
            DialogMessage = $"Tên dự án “{title}” đã được sử dụng.";
            return;
        }

        var isProjectNameChanged =
            !string.Equals(SelectedProject.Title, title, StringComparison.Ordinal);
        try
        {
            if (isProjectNameChanged &&
                await GoogleDriveStorage.Shared.IsProjectNameInUseAsync(
                    "companies", title, SelectedProject.Id))
            {
                DialogMessage = $"Tên dự án “{title}” đã được sử dụng trên Google Drive.";
                return;
            }

            if (SelectedProject.SourceStorageType == "GoogleDrive" &&
                isProjectNameChanged)
                await GoogleDriveStorage.Shared.EnsureProjectFolderAsync(
                    "companies", SelectedProject.Id, title);
        }
        catch (Exception exception) when (
            exception is Google.GoogleApiException or HttpRequestException or
                IOException or InvalidOperationException or TaskCanceledException)
        {
            DialogMessage = $"Không thể kiểm tra tên dự án trên Google Drive: {exception.Message}";
            return;
        }

        try
        {
            var response = await CompanyApiContext.PatchRequiredAsync<ProjectResponse>(
                $"projects/{SelectedProject.Id:D}",
                new { Name = title, Description = EditedDescription.Trim(), Visibility = "Company", CourseId = (Guid?)null });
            ReplaceSelectedProject(ToProject(response) with
            {
                Category = SelectedProject.Category,
                Members = SelectedProject.Members,
                SourceStoragePath = SelectedProject.SourceStoragePath,
                SourceStorageType = SelectedProject.SourceStorageType
            });
            StatusMessage = $"Đã cập nhật thông tin dự án {SelectedProject.Title}.";
            CloseDialog();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DialogMessage = exception.Message;
        }
    }

    private void RequestStatusChange(object? parameter)
    {
        if (parameter is not string action)
            throw new ArgumentException("Thao tác trạng thái dự án không hợp lệ.", nameof(parameter));

        _pendingStatus = action switch
        {
            "Pause" when CanPauseSelectedProject => CompanyProjectStatus.Paused,
            "Resume" when CanResumeSelectedProject => CompanyProjectStatus.InProgress,
            "Complete" when CanCompleteSelectedProject => CompanyProjectStatus.Completed,
            "Cancel" when CanCancelSelectedProject => CompanyProjectStatus.Cancelled,
            _ => null
        };
        if (_pendingStatus is null)
            return;

        ActionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(PendingStatusLabel));
        IsActionDialogOpen = true;
    }

    private void ConfirmStatusChange()
    {
        _ = ConfirmStatusChangeAsync();
    }

    private async Task ConfirmStatusChangeAsync()
    {
        if (_pendingStatus is null)
            throw new InvalidOperationException("Chưa chọn thao tác trạng thái dự án.");

        var reason = ActionReason.Trim();
        if (reason.Length == 0)
        {
            DialogMessage = "Vui lòng nhập lý do thay đổi trạng thái.";
            return;
        }

        var status = _pendingStatus.Value;
        var action = status switch
        {
            CompanyProjectStatus.Paused => "pause",
            CompanyProjectStatus.InProgress => "resume",
            CompanyProjectStatus.Completed => "complete",
            CompanyProjectStatus.Cancelled => "cancel",
            _ => throw new InvalidOperationException("Trạng thái dự án không được hỗ trợ.")
        };
        try
        {
            await CompanyApiContext.PostRequiredAsync<OperationResponse>(
                $"projects/{SelectedProject.Id:D}/{action}",
                status == CompanyProjectStatus.Cancelled ? new { Reason = reason } : null);
            ReplaceSelectedProject(SelectedProject with { Status = status, LastUpdated = "Vừa cập nhật" });
            StatusMessage = $"Đã chuyển dự án sang trạng thái {SelectedProject.StatusLabel}.";
            CloseDialog();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DialogMessage = exception.Message;
        }
    }

    private void ReplaceSelectedProject(CompanyProject updatedProject)
    {
        var index = Projects.IndexOf(SelectedProject);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy dự án {SelectedProject.Id} trong danh sách.");

        Projects[index] = updatedProject;
        PersistProjects();
        SelectedProject = updatedProject;
    }

    private void PersistProjects() => _storage.Save(Projects.ToList());

    private async Task SaveProjectMembersAsync(IReadOnlyList<CompanyProjectMember> members)
    {
        foreach (var existing in SelectedProject.Members)
        {
            if (members.All(member => !member.Name.Equals(existing.Name, StringComparison.OrdinalIgnoreCase)))
            {
                DialogMessage = "API không hỗ trợ xóa thành viên khác khỏi dự án.";
                return;
            }
        }

        try
        {
            foreach (var member in members)
            {
                if (!_staffIdsByName.TryGetValue(member.Name, out var userId))
                    throw new ApiServices.ApiException($"Không tìm thấy mã nhân sự cho {member.Name}.");
                if (_projectMembers.TryGetValue((SelectedProject.Id, member.Name), out var existing))
                {
                    if (!string.Equals(existing.Role, member.Role, StringComparison.OrdinalIgnoreCase))
                        await CompanyApiContext.PatchRequiredAsync<ProjectMemberResponse>(
                            $"projects/{SelectedProject.Id:D}/members/{userId:D}/role",
                            new { Role = member.Role });
                }
                else
                {
                    await CompanyApiContext.PostRequiredAsync<ProjectMemberResponse>(
                        $"projects/{SelectedProject.Id:D}/members",
                        new { UserId = userId, Role = member.Role, Message = (string?)null });
                }
            }
            ReplaceSelectedProject(SelectedProject with { Members = members });
            StatusMessage = $"Đã cập nhật thành viên và vai trò của dự án “{SelectedProject.Title}”.";
            CloseDialog();
            await LoadProjectsAsync();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DialogMessage = exception.Message;
        }
    }

    private async Task LoadProjectsAsync()
    {
        try
        {
            var page = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<ProjectResponse>>(
                "projects?role=Company&page=1&pageSize=100");
            _availableStaff.Clear();
            _staffIdsByName.Clear();
            if (CompanyApiContext.CompanyId is { } companyId)
            {
                var staff = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<StaffResponse>>(
                    $"companies/{companyId:D}/staff?page=1&pageSize=100");
                foreach (var member in staff.Items.Where(item => item.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)))
                {
                    _availableStaff.Add(member);
                    _staffIdsByName[member.DisplayName] = member.UserId;
                }
            }

            var localMetadata = _storage.Load() ?? [];
            var byId = localMetadata.ToDictionary(project => project.Id);
            _projectMembers.Clear();
            var loaded = new List<CompanyProject>();
            foreach (var item in page.Items)
            {
                var project = ToProject(item);
                var memberPage = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<ProjectMemberResponse>>(
                    $"projects/{item.Id:D}/members?page=1&pageSize=100");
                var members = memberPage.Items.Select(member =>
                {
                    _projectMembers[(item.Id, member.DisplayName)] = member;
                    return new CompanyProjectMember(member.DisplayName, member.Role);
                }).ToArray();
                project = project with { Members = members };
                if (byId.TryGetValue(item.Id, out var saved))
                    project = project with { SourceStoragePath = saved.SourceStoragePath, SourceStorageType = saved.SourceStorageType };
                loaded.Add(project);
            }
            Projects.Clear();
            foreach (var project in loaded)
                Projects.Add(project);
            SelectedProject = Projects.FirstOrDefault() ?? EmptyProject;
            OnPropertyChanged(nameof(HasProjects));
            OnPropertyChanged(nameof(HasNoProjects));
            DataNotice = "DỮ LIỆU TỪ API · Tệp mã nguồn vẫn được quản lý cục bộ/Google Drive.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            Projects.Clear();
            SelectedProject = EmptyProject;
            OnPropertyChanged(nameof(HasProjects));
            OnPropertyChanged(nameof(HasNoProjects));
            DataNotice = exception.Message;
        }
    }

    private static CompanyProject ToProject(ProjectResponse item) =>
        new(item.Id, item.Name, item.Description, string.Empty, ParseStatus(item.Status),
            item.UpdatedAt.ToLocalTime().ToString("dd/MM/yyyy"), string.Empty, []);

    private static CompanyProjectStatus ParseStatus(string status) => status.ToLowerInvariant() switch
    {
        "paused" => CompanyProjectStatus.Paused,
        "completed" => CompanyProjectStatus.Completed,
        "cancelled" or "canceled" => CompanyProjectStatus.Cancelled,
        _ => CompanyProjectStatus.InProgress
    };

    private static CompanyProject EmptyProject { get; } =
        new(Guid.Empty, string.Empty, string.Empty, string.Empty, CompanyProjectStatus.Cancelled,
            string.Empty, string.Empty, []);
    private sealed record ProjectResponse(
        Guid Id, string Name, string Description, string Status, string OwnerName, DateTimeOffset UpdatedAt);
    private sealed record StaffResponse(Guid UserId, string DisplayName, string Email, string MemberType, string Status, string? DepartmentRole);
    private sealed record ProjectMemberResponse(Guid UserId, string DisplayName, string Role, string Status);
    private sealed record OperationResponse(Guid? Id, string Status, string Message);

    private void CloseDialog()
    {
        IsEditDialogOpen = false;
        IsActionDialogOpen = false;
        IsCreateDialogOpen = false;
        IsMembersDialogOpen = false;
        _pendingStatus = null;
        ActionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(PendingStatusLabel));
    }
}

