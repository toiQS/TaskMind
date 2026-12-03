using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyProjectsViewModel : ViewModelBase
{
    private CompanyProject _selectedProject;
    private string _editedTitle = string.Empty;
    private string _editedDescription = string.Empty;
    private string _newProjectTitle = string.Empty;
    private string _newProjectDescription = string.Empty;
    private string _newProjectCategory = string.Empty;
    private string _actionReason = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private CompanyProjectStatus? _pendingStatus;
    private bool _isEditDialogOpen;
    private bool _isActionDialogOpen;
    private bool _isCreateDialogOpen;
    private bool _isMembersDialogOpen;

    public CompanyProjectsViewModel()
    {
        Projects =
        [
            new("PRJ-001", "Nền tảng học tập số",
                "Phát triển nền tảng học tập trực tuyến cho doanh nghiệp, hỗ trợ quản lý khóa học và theo dõi tiến độ.",
                "Phát triển sản phẩm",
                CompanyProjectStatus.InProgress,
                "12/04/2026", "Cập nhật 45 phút trước",
                [
                    new("Nguyễn Hoàng Yến", "Owner"),
                    new("Lê Minh Khang", "Project Manager"),
                    new("Phạm Quốc Bảo", "Member"),
                    new("Võ Ngọc Mai", "Member")
                ]),
            new("PRJ-002", "GreenTech",
                "Ứng dụng quản lý và tối ưu mức tiêu thụ năng lượng cho doanh nghiệp.",
                "Ứng dụng công nghệ",
                CompanyProjectStatus.InProgress,
                "02/06/2026", "Cập nhật 2 giờ trước",
                [
                    new("Nguyễn Hoàng Yến", "Owner"),
                    new("Trần Minh Phúc", "Project Manager"),
                    new("Đặng Gia Hân", "Member")
                ]),
            new("PRJ-003", "Cổng thông tin nội bộ",
                "Xây dựng cổng thông tin nội bộ phục vụ hoạt động và truyền thông doanh nghiệp.",
                "Chuyển đổi số",
                CompanyProjectStatus.Paused,
                "18/08/2026", "Cập nhật hôm qua",
                [
                    new("Nguyễn Hoàng Yến", "Owner"),
                    new("Lê Minh Khang", "Project Manager")
                ]),
            new("PRJ-004", "Ứng dụng chăm sóc khách hàng",
                "Nâng cấp trải nghiệm hỗ trợ và chăm sóc khách hàng.",
                "Sản phẩm",
                CompanyProjectStatus.Completed,
                "05/02/2026", "Hoàn thành 27/11/2026",
                [
                    new("Nguyễn Hoàng Yến", "Owner"),
                    new("Phạm Quốc Bảo", "Member")
                ])
        ];
        _selectedProject = Projects[0];
        ProjectMemberOptions = [];
        CreateProjectCommand = new RelayCommand(_ => OpenCreateProjectDialog());
        SaveNewProjectCommand = new RelayCommand(_ => SaveNewProject());
        OpenProjectMembersCommand = new RelayCommand(_ => OpenProjectMembersDialog());
        SaveProjectMembersCommand = new RelayCommand(_ => SaveProjectMembers());
        OpenEditProjectCommand = new RelayCommand(_ => OpenEditProject());
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
        SaveProjectDetailsCommand = new RelayCommand(_ => SaveProjectDetails());
        RequestStatusChangeCommand = new RelayCommand(RequestStatusChange);
        ConfirmStatusChangeCommand = new RelayCommand(_ => ConfirmStatusChange());
    }

    public ObservableCollection<CompanyProject> Projects { get; }
    public ObservableCollection<ProjectMemberAssignmentOption> ProjectMemberOptions { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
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
    public RelayCommand SaveNewProjectCommand { get; }
    public RelayCommand OpenProjectMembersCommand { get; }
    public RelayCommand SaveProjectMembersCommand { get; }
    public RelayCommand OpenEditProjectCommand { get; }
    public RelayCommand CloseDialogCommand { get; }
    public RelayCommand SaveProjectDetailsCommand { get; }
    public RelayCommand RequestStatusChangeCommand { get; }
    public RelayCommand ConfirmStatusChangeCommand { get; }

    private void OpenCreateProjectDialog()
    {
        NewProjectTitle = string.Empty;
        NewProjectDescription = string.Empty;
        NewProjectCategory = string.Empty;
        ResetMemberOptions([]);
        var owner = ProjectMemberOptions.First(option => option.Name == "Nguyễn Hoàng Yến");
        owner.IsSelected = true;
        owner.Role = "Owner";
        DialogMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private void SaveNewProject()
    {
        var title = NewProjectTitle.Trim();
        if (title.Length == 0)
        {
            DialogMessage = "Tên dự án không được để trống.";
            return;
        }

        var category = NewProjectCategory.Trim();
        if (category.Length == 0)
        {
            DialogMessage = "Vui lòng nhập lĩnh vực dự án.";
            return;
        }

        var members = GetSelectedProjectMembers();
        if (members is null)
            return;

        var project = new CompanyProject(
            NextProjectId(),
            title,
            NewProjectDescription.Trim(),
            category,
            CompanyProjectStatus.InProgress,
            DateTime.Now.ToString("dd/MM/yyyy"),
            "Vừa tạo",
            members);
        Projects.Insert(0, project);
        SelectedProject = project;
        StatusMessage = $"Đã tạo dự án “{title}” và phân công {members.Length} thành viên trong bản xem trước.";
        CloseDialog();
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

        ReplaceSelectedProject(SelectedProject with
        {
            Members = members,
            LastUpdated = "Vừa cập nhật thành viên"
        });
        StatusMessage = $"Đã cập nhật thành viên và vai trò của dự án “{SelectedProject.Title}” trong bản xem trước.";
        CloseDialog();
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
        foreach (var (name, position) in AvailableProjectMembers)
        {
            var assignment = assignedMembers.FirstOrDefault(member => member.Name == name);
            ProjectMemberOptions.Add(new ProjectMemberAssignmentOption(
                name,
                position,
                ProjectRoles,
                assignment is not null,
                assignment?.Role ?? "Member"));
        }
    }

    private string NextProjectId()
    {
        var nextId = 1;
        while (Projects.Any(project => project.Id == $"PRJ-{nextId:000}"))
            nextId++;
        return $"PRJ-{nextId:000}";
    }

    private static IReadOnlyList<(string Name, string Position)> AvailableProjectMembers { get; } =
    [
        ("Nguyễn Hoàng Yến", "Quản lý dự án"),
        ("Lê Minh Khang", "Kỹ sư phần mềm"),
        ("Phạm Quốc Bảo", "Thiết kế sản phẩm"),
        ("Võ Ngọc Mai", "Kỹ sư phần mềm"),
        ("Trần Minh Phúc", "Quản lý kỹ thuật"),
        ("Đặng Gia Hân", "Chuyên viên tuyển dụng")
    ];

    private void OpenEditProject()
    {
        if (!IsSelectedProjectEditable)
            return;

        EditedTitle = SelectedProject.Title;
        EditedDescription = SelectedProject.Description;
        DialogMessage = string.Empty;
        IsEditDialogOpen = true;
    }

    private void SaveProjectDetails()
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

        ReplaceSelectedProject(SelectedProject with
        {
            Title = title,
            Description = EditedDescription.Trim(),
            LastUpdated = "Vừa cập nhật trong bản xem trước"
        });
        StatusMessage = $"Đã cập nhật thông tin dự án {SelectedProject.Title} trong bản xem trước.";
        CloseDialog();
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
        if (_pendingStatus is null)
            throw new InvalidOperationException("Chưa chọn thao tác trạng thái dự án.");

        var reason = ActionReason.Trim();
        if (reason.Length == 0)
        {
            DialogMessage = "Vui lòng nhập lý do thay đổi trạng thái.";
            return;
        }

        var status = _pendingStatus.Value;
        ReplaceSelectedProject(SelectedProject with
        {
            Status = status,
            LastUpdated = "Vừa cập nhật trong bản xem trước"
        });
        StatusMessage = $"Đã chuyển dự án sang trạng thái {SelectedProject.StatusLabel} trong bản xem trước.";
        CloseDialog();
    }

    private void ReplaceSelectedProject(CompanyProject updatedProject)
    {
        var index = Projects.IndexOf(SelectedProject);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy dự án {SelectedProject.Id} trong danh sách.");

        Projects[index] = updatedProject;
        SelectedProject = updatedProject;
    }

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

public sealed class ProjectMemberAssignmentOption : ViewModelBase
{
    private bool _isSelected;
    private string _role;

    public ProjectMemberAssignmentOption(
        string name,
        string position,
        IReadOnlyList<string> roles,
        bool isSelected,
        string role)
    {
        Name = name;
        Position = position;
        Roles = roles;
        _isSelected = isSelected;
        _role = role;
    }

    public string Name { get; }
    public string Position { get; }
    public IReadOnlyList<string> Roles { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string Role
    {
        get => _role;
        set => SetProperty(ref _role, value);
    }
}

