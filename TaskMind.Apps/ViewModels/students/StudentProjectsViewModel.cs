using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Net.Mail;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Students;

public sealed record StudentIndependentProjectMember(
    string StudentCode,
    string Name,
    string Email,
    string Role);

public sealed class StudentProjectInvitation(
    string studentCode,
    string studentName,
    string email,
    DateTime sentAt) : ViewModelBase
{
    private string _status = "Pending";

    public string StudentCode { get; } = studentCode;
    public string StudentName { get; } = studentName;
    public string Email { get; } = email;
    public DateTime SentAt { get; } = sentAt;
    public string Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
                OnPropertyChanged(nameof(StatusLabel));
        }
    }

    public string StatusLabel => Status switch
    {
        "Pending" => "Chờ xác nhận",
        "Accepted" => "Đã xác nhận",
        "Declined" => "Đã từ chối",
        _ => throw new InvalidOperationException($"Trạng thái lời mời không hợp lệ: {Status}.")
    };
}

public sealed class StudentIndependentProject : ViewModelBase
{
    public StudentIndependentProject(
        StudentProject project,
        DateTime createdAt,
        StudentIndependentProjectMember owner)
    {
        Project = project;
        CreatedAt = createdAt;
        Members = [owner];
        Invitations = [];
        Members.CollectionChanged += (_, _) => OnPropertyChanged(nameof(MemberCount));
        Invitations.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasInvitations));
            OnPropertyChanged(nameof(HasNoInvitations));
        };
    }

    public StudentProject Project { get; }
    public string Id => Project.Id;
    public string Title => Project.Title;
    public string Description => Project.Description;
    public DateTime CreatedAt { get; }
    public ObservableCollection<StudentIndependentProjectMember> Members { get; }
    public ObservableCollection<StudentProjectInvitation> Invitations { get; }
    public int MemberCount => Members.Count;
    public bool HasInvitations => Invitations.Count > 0;
    public bool HasNoInvitations => !HasInvitations;
}

public sealed record StudentProjectInviteCandidate(string StudentCode, string Name, string Email);

public sealed class StudentProjectMemberOption : ViewModelBase
{
    private bool _isSelected;

    public StudentProjectMemberOption(string studentCode, string name, bool isLeader)
    {
        StudentCode = studentCode;
        Name = name;
        IsLeader = isLeader;
        _isSelected = isLeader;
    }

    public string StudentCode { get; }
    public string Name { get; }
    public bool IsLeader { get; }
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (IsLeader && !value)
                return;
            SetProperty(ref _isSelected, value);
        }
    }
}

public sealed class StudentProjectsViewModel : ViewModelBase
{
    public const string PreviewStudentCode = "HV001";
    public const string PreviewStudentName = "Nguyễn Minh Anh";
    public const string PreviewStudentEmail = "minh.anh@taskmind.edu.vn";
    private const string PreviewClassName = "Lập trình .NET";
    private static readonly ObservableCollection<StudentIndependentProject> IndependentProjects = [];
    private static readonly ObservableCollection<StudentProject> AssignedProjects = CreateAssignedProjects();
    private readonly ObservableCollection<TeacherProjectTopic> _topics = TeacherProjectTopicStore.Topics;
    private readonly HashSet<TeacherProjectTopic> _observedTopics = [];
    private TeacherProjectTopic? _selectedTopic;
    private StudentIndependentProject? _selectedIndependentProject;
    private StudentProjectInviteCandidate? _inviteCandidate;
    private string _selectedWorkspace = "Independent";
    private string _newProjectTitle = string.Empty;
    private string _newProjectDescription = string.Empty;
    private string _inviteEmail = string.Empty;
    private string _statusMessage = string.Empty;
    private string _selectedProjectTab = "Members";
    private bool _isCreateProjectDialogOpen;
    private bool _isInviteDialogOpen;

    public StudentProjectsViewModel()
    {
        AvailableTopics = [];
        MemberOptions = [];
        MyTeams = [];
        CreatedProjects = IndependentProjects;
        ExistingProjects = AssignedProjects;
        SubmitTeamCommand = new RelayCommand(_ => SubmitTeam(), _ => CanSubmitTeam);
        CreateIndependentProjectCommand = new RelayCommand(_ => OpenCreateProjectDialog());
        SaveIndependentProjectCommand = new RelayCommand(_ => CreateIndependentProject());
        OpenInviteProjectDialogCommand = new RelayCommand(_ => OpenInviteProjectDialog());
        SearchInviteCandidateCommand = new RelayCommand(_ => SearchInviteCandidate());
        SendProjectInvitationCommand = new RelayCommand(_ => SendProjectInvitation(), _ => CanSendProjectInvitation);
        AcceptProjectInvitationCommand = new RelayCommand(AcceptProjectInvitation);
        DeclineProjectInvitationCommand = new RelayCommand(DeclineProjectInvitation);
        SelectWorkspaceCommand = new RelayCommand(SelectWorkspace);
        OpenProjectDetailsCommand = new RelayCommand(OpenProjectDetails);
        SelectProjectTabCommand = new RelayCommand(SelectProjectTab);
        CloseProjectDialogCommand = new RelayCommand(_ => CloseProjectDialogs());
        _topics.CollectionChanged += OnTopicsChanged;
        RefreshTopics();
        SelectedTopic = AvailableTopics.FirstOrDefault();
        SelectedIndependentProject = CreatedProjects.FirstOrDefault();
    }

    public ObservableCollection<TeacherProjectTopic> AvailableTopics { get; }
    public ObservableCollection<StudentProjectMemberOption> MemberOptions { get; }
    public ObservableCollection<TeacherProjectTeam> MyTeams { get; }
    public ObservableCollection<StudentIndependentProject> CreatedProjects { get; }
    public ObservableCollection<StudentProject> ExistingProjects { get; }
    public RelayCommand SubmitTeamCommand { get; }
    public RelayCommand CreateIndependentProjectCommand { get; }
    public RelayCommand SaveIndependentProjectCommand { get; }
    public RelayCommand OpenInviteProjectDialogCommand { get; }
    public RelayCommand SearchInviteCandidateCommand { get; }
    public RelayCommand SendProjectInvitationCommand { get; }
    public RelayCommand AcceptProjectInvitationCommand { get; }
    public RelayCommand DeclineProjectInvitationCommand { get; }
    public RelayCommand SelectWorkspaceCommand { get; }
    public RelayCommand OpenProjectDetailsCommand { get; }
    public RelayCommand SelectProjectTabCommand { get; }
    public RelayCommand CloseProjectDialogCommand { get; }
    public string DataNotice =>
        "DỰ ÁN TỰ TẠO KHÔNG CẦN ĐỀ TÀI GIẢNG VIÊN · CHỈ HỌC VIÊN ĐANG HỌC TẠI TRƯỜNG MỚI ĐƯỢC THAM GIA · DỮ LIỆU XEM TRƯỚC";
    public bool HasTopics => AvailableTopics.Count > 0;
    public bool HasNoTopics => !HasTopics;
    public bool HasSelectedTopic => SelectedTopic is not null;
    public bool HasMyTeams => MyTeams.Count > 0;
    public bool HasNoMyTeams => !HasMyTeams;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasCreatedProjects => CreatedProjects.Count > 0;
    public bool HasNoCreatedProjects => !HasCreatedProjects;
    public bool HasSelectedIndependentProject => SelectedIndependentProject is not null;
    public bool HasNoSelectedIndependentProject => !HasSelectedIndependentProject;
    public bool HasInviteCandidate => InviteCandidate is not null;
    public bool IsAnyProjectDialogOpen => IsCreateProjectDialogOpen || IsInviteDialogOpen;
    public bool IsCreateProjectDialogOpen
    {
        get => _isCreateProjectDialogOpen;
        private set
        {
            if (SetProperty(ref _isCreateProjectDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyProjectDialogOpen));
        }
    }

    public bool IsInviteDialogOpen
    {
        get => _isInviteDialogOpen;
        private set
        {
            if (SetProperty(ref _isInviteDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyProjectDialogOpen));
        }
    }

    public bool IsMembersTabSelected => _selectedProjectTab == "Members";
    public bool IsInvitationsTabSelected => _selectedProjectTab == "Invitations";
    public bool IsIndependentWorkspaceSelected => _selectedWorkspace == "Independent";
    public bool IsTeacherTopicWorkspaceSelected => _selectedWorkspace == "TeacherTopics";
    public bool CanSendProjectInvitation =>
        SelectedIndependentProject is not null &&
        InviteCandidate is not null &&
        !SelectedIndependentProject.Members.Any(member =>
            member.StudentCode.Equals(InviteCandidate.StudentCode, StringComparison.OrdinalIgnoreCase)) &&
        !SelectedIndependentProject.Invitations.Any(invitation =>
            invitation.StudentCode.Equals(InviteCandidate.StudentCode, StringComparison.OrdinalIgnoreCase) &&
            invitation.Status == "Pending");
    public bool CanSubmitTeam =>
        SelectedTopic is { IsOpen: true } topic &&
        MemberOptions.Count(option => option.IsSelected) <= topic.MaxTeamSize &&
        MemberOptions.Any(option => option.IsLeader && option.IsSelected);
    public int SelectedMemberCount => MemberOptions.Count(option => option.IsSelected);
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public event Action<StudentProject>? ProjectDetailsRequested;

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

    public string InviteEmail
    {
        get => _inviteEmail;
        set
        {
            if (SetProperty(ref _inviteEmail, value))
            {
                InviteCandidate = null;
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public StudentProjectInviteCandidate? InviteCandidate
    {
        get => _inviteCandidate;
        private set
        {
            if (SetProperty(ref _inviteCandidate, value))
            {
                OnPropertyChanged(nameof(HasInviteCandidate));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public StudentIndependentProject? SelectedIndependentProject
    {
        get => _selectedIndependentProject;
        set
        {
            if (!SetProperty(ref _selectedIndependentProject, value))
                return;

            InviteEmail = string.Empty;
            InviteCandidate = null;
            OnPropertyChanged(nameof(HasSelectedIndependentProject));
            OnPropertyChanged(nameof(HasNoSelectedIndependentProject));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void OpenCreateProjectDialog()
    {
        NewProjectTitle = string.Empty;
        NewProjectDescription = string.Empty;
        StatusMessage = string.Empty;
        IsCreateProjectDialogOpen = true;
    }

    private void OpenInviteProjectDialog()
    {
        if (SelectedIndependentProject is null)
        {
            StatusMessage = "Chọn một dự án trước khi mời thành viên.";
            return;
        }

        InviteEmail = string.Empty;
        InviteCandidate = null;
        StatusMessage = string.Empty;
        IsInviteDialogOpen = true;
    }

    private void CloseProjectDialogs()
    {
        IsCreateProjectDialogOpen = false;
        IsInviteDialogOpen = false;
        InviteCandidate = null;
    }

    private void SelectProjectTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Members" or "Invitations"))
            throw new ArgumentException("Thẻ thông tin dự án không hợp lệ.", nameof(parameter));

        if (_selectedProjectTab == tab)
            return;

        _selectedProjectTab = tab;
        OnPropertyChanged(nameof(IsMembersTabSelected));
        OnPropertyChanged(nameof(IsInvitationsTabSelected));
    }

    public TeacherProjectTopic? SelectedTopic
    {
        get => _selectedTopic;
        set
        {
            if (!SetProperty(ref _selectedTopic, value))
                return;
            RefreshMemberOptions();
            RefreshMyTeams();
            OnPropertyChanged(nameof(HasSelectedTopic));
            OnPropertyChanged(nameof(HasMyTeams));
            OnPropertyChanged(nameof(HasNoMyTeams));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void SelectWorkspace(object? parameter)
    {
        if (parameter is not string workspace || workspace is not ("Independent" or "TeacherTopics"))
            throw new ArgumentException("Khu vực dự án không hợp lệ.", nameof(parameter));

        _selectedWorkspace = workspace;
        OnPropertyChanged(nameof(IsIndependentWorkspaceSelected));
        OnPropertyChanged(nameof(IsTeacherTopicWorkspaceSelected));
    }

        private void CreateIndependentProject()
        {
            var title = NewProjectTitle.Trim();
            if (title.Length == 0)
            {
                StatusMessage = "Vui lòng nhập tên dự án.";
                return;
            }

            var owner = FindEnrolledStudentByEmail(PreviewStudentEmail);
            if (owner is null)
                throw new InvalidOperationException("Không thể tạo dự án vì tài khoản hiện tại không có trong danh sách học viên đang học của trường.");

            var studentProject = new StudentProject(
                $"STU-PRJ-{Guid.NewGuid():N}",
                title,
                NewProjectDescription.Trim(),
                "Dự án tự tạo · Nhà trường",
                "Trưởng nhóm",
                "Đang thực hiện",
                "Vừa tạo",
                [
                    new StudentProjectMember(owner.Name, "Trưởng nhóm", GetInitials(owner.Name))
                ],
                []);
            var project = new StudentIndependentProject(
                studentProject,
                DateTime.Now,
                new(owner.StudentCode, owner.Name, owner.Email, "Trưởng nhóm"));
            CreatedProjects.Insert(0, project);
            SelectedIndependentProject = project;
            ExistingProjects.Insert(0, studentProject);
            NewProjectTitle = string.Empty;
            NewProjectDescription = string.Empty;
            StatusMessage = $"Đã tạo dự án “{title}”. Bạn có thể tìm học viên bằng email để gửi lời mời.";
            IsCreateProjectDialogOpen = false;
            OnPropertyChanged(nameof(HasCreatedProjects));
            OnPropertyChanged(nameof(HasNoCreatedProjects));
        }

        private void SearchInviteCandidate()
        {
            var email = InviteEmail.Trim();
            if (!MailAddress.TryCreate(email, out var address) ||
                !address.Address.Equals(email, StringComparison.OrdinalIgnoreCase))
            {
                InviteCandidate = null;
                StatusMessage = "Nhập địa chỉ email hợp lệ của học viên.";
                return;
            }

            var student = FindEnrolledStudentByEmail(email);
            if (student is null)
            {
                InviteCandidate = null;
                StatusMessage = "Không tìm thấy email trong danh sách học viên đang học tại trường. Chỉ học viên hợp lệ mới được mời tham gia.";
                return;
            }

            if (SelectedIndependentProject is null)
            {
                InviteCandidate = null;
                StatusMessage = "Hãy chọn một dự án trước khi tìm thành viên.";
                return;
            }

            if (SelectedIndependentProject.Members.Any(member =>
                    member.StudentCode.Equals(student.StudentCode, StringComparison.OrdinalIgnoreCase)))
            {
                InviteCandidate = null;
                StatusMessage = $"{student.Name} đã là thành viên của dự án này.";
                return;
            }

            if (SelectedIndependentProject.Invitations.Any(invitation =>
                    invitation.StudentCode.Equals(student.StudentCode, StringComparison.OrdinalIgnoreCase) &&
                    invitation.Status == "Pending"))
            {
                InviteCandidate = null;
                StatusMessage = $"Lời mời tới {student.Name} đang chờ xác nhận.";
                return;
            }

            InviteCandidate = new(student.StudentCode, student.Name, student.Email);
            StatusMessage = $"Đã xác minh {student.Name} là học viên đang học tại trường. Gửi lời mời để họ xác nhận tham gia.";
        }

        private void SendProjectInvitation()
        {
            var project = SelectedIndependentProject ??
                          throw new InvalidOperationException("Chưa chọn dự án để mời thành viên.");
            var candidate = InviteCandidate ??
                            throw new InvalidOperationException("Chưa tìm thấy học viên hợp lệ để mời.");
            var student = FindEnrolledStudentByEmail(candidate.Email);
            if (student is null || !student.StudentCode.Equals(candidate.StudentCode, StringComparison.OrdinalIgnoreCase))
            {
                InviteCandidate = null;
                StatusMessage = "Không thể gửi lời mời: học viên không còn trong danh sách đang học của trường.";
                return;
            }
            if (!CanSendProjectInvitation)
            {
                StatusMessage = "Học viên này đã là thành viên hoặc đang có lời mời chờ xác nhận.";
                return;
            }

            project.Invitations.Insert(0, new(student.StudentCode, student.Name, student.Email, DateTime.Now));
            InviteCandidate = null;
            InviteEmail = string.Empty;
            IsInviteDialogOpen = false;
            StatusMessage = $"Đã gửi lời mời tới {student.Name}. Họ chỉ được thêm vào dự án sau khi xác nhận.";
        }

        private void AcceptProjectInvitation(object? parameter)
        {
            var project = SelectedIndependentProject ??
                          throw new InvalidOperationException("Chưa chọn dự án.");
            if (parameter is not StudentProjectInvitation invitation || !project.Invitations.Contains(invitation))
                throw new ArgumentException("Lời mời không thuộc dự án đang chọn.", nameof(parameter));
            if (invitation.Status != "Pending")
            {
                StatusMessage = "Lời mời này đã được xử lý.";
                return;
            }

            var student = FindEnrolledStudentByEmail(invitation.Email);
            if (student is null || !student.StudentCode.Equals(invitation.StudentCode, StringComparison.OrdinalIgnoreCase))
            {
                StatusMessage = "Không thể xác nhận: tài khoản không còn là học viên đang học tại trường.";
                return;
            }

            invitation.Status = "Accepted";
            if (!project.Members.Any(member =>
                    member.StudentCode.Equals(student.StudentCode, StringComparison.OrdinalIgnoreCase)))
            {
                project.Members.Add(new(student.StudentCode, student.Name, student.Email, "Thành viên"));
                project.Project.UpdateMembers(project.Members.Select(member =>
                    new StudentProjectMember(member.Name, member.Role, GetInitials(member.Name))));
                StudentProjectWorkspaceFactory.RefreshMembers(project.Project);
            }
            StatusMessage = $"{student.Name} đã xác nhận và được thêm vào dự án.";
            CommandManager.InvalidateRequerySuggested();
        }

        private void DeclineProjectInvitation(object? parameter)
        {
            var project = SelectedIndependentProject ??
                          throw new InvalidOperationException("Chưa chọn dự án.");
            if (parameter is not StudentProjectInvitation invitation || !project.Invitations.Contains(invitation))
                throw new ArgumentException("Lời mời không thuộc dự án đang chọn.", nameof(parameter));
            if (invitation.Status != "Pending")
            {
                StatusMessage = "Lời mời này đã được xử lý.";
                return;
            }

            invitation.Status = "Declined";
            StatusMessage = $"Đã từ chối lời mời của {project.Title}.";
            CommandManager.InvalidateRequerySuggested();
        }

    private static SchoolClassStudent? FindEnrolledStudentByEmail(string email)
    {
        var student = SchoolStudentsViewModel.StudentRecords.FirstOrDefault(record =>
            !record.IsArchived &&
            record.AdmissionStatus is "Đang học" or "Đạt chuẩn" &&
            record.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        return student is null
            ? null
            : new(
                student.Id,
                student.StudentCode,
                student.Name,
                student.Evaluations.ToArray(),
                student.Email);
    }

    private void OpenProjectDetails(object? parameter)
    {
        var project = parameter as StudentProject ??
                      throw new ArgumentException("Dự án cần mở chi tiết không hợp lệ.", nameof(parameter));
        if (!ExistingProjects.Contains(project) &&
            !CreatedProjects.Any(created => ReferenceEquals(created.Project, project)))
            throw new ArgumentException("Dự án không thuộc danh sách của học viên hiện tại.", nameof(parameter));

        ProjectDetailsRequested?.Invoke(project);
    }

    private static string GetInitials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "HV",
            1 => parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant(),
            _ => $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
        };
    }

    private static ObservableCollection<StudentProject> CreateAssignedProjects() =>
    [
        new(
            "EDU-PRJ-001",
            "Ứng dụng quản lý lớp học",
            "Xây dựng nền tảng hỗ trợ giảng viên và học viên quản lý hoạt động học tập.",
            "Đồ án môn Lập trình .NET",
            "Trưởng nhóm · Lập trình giao diện",
            "Đang thực hiện",
            "Cập nhật hôm nay",
            [
                new("Nguyễn Minh Anh", "Trưởng nhóm · Lập trình giao diện", "MA"),
                new("Trần Quốc Bảo", "Lập trình Backend", "QB"),
                new("Võ Ngọc Mai", "Thiết kế sản phẩm", "NM")
            ],
            [
                new("Phân tích yêu cầu", "Hoàn thành 25/11",
                [
                    new("Thống nhất yêu cầu nghiệp vụ", true, "Nguyễn Minh Anh", 2),
                    new("Phác thảo luồng người dùng", true, "Võ Ngọc Mai", 1)
                ]),
                new("Phát triển tính năng", "Hạn 12/12/2026",
                [
                    new("Xây dựng màn hình quản lý lớp", true, "Nguyễn Minh Anh", 3),
                    new("Tích hợp danh sách học viên", false, "Trần Quốc Bảo", 3),
                    new("Hoàn thiện giao diện lịch học", false, "Võ Ngọc Mai", 2)
                ]),
                new("Báo cáo và nghiệm thu", "Hạn 18/12/2026",
                [
                    new("Viết báo cáo đồ án", false, "Nguyễn Minh Anh", 2),
                    new("Chuẩn bị thuyết trình", false, "Trần Quốc Bảo", 2)
                ])
            ]),
        new(
            "EDU-PRJ-002",
            "GreenTech - Giải pháp năng lượng xanh",
            "Dự án liên môn về theo dõi mức tiêu thụ năng lượng và đề xuất giải pháp tiết kiệm.",
            "Dự án liên môn · Nhà trường",
            "Thành viên · Phân tích dữ liệu",
            "Đang thực hiện",
            "Cập nhật hôm qua",
            [
                new("Nguyễn Minh Anh", "Phân tích dữ liệu", "MA"),
                new("Phạm Quốc Bảo", "Trưởng nhóm", "QB"),
                new("Lê Thu Hà", "Nghiên cứu", "TH")
            ],
            [
                new("Khảo sát dữ liệu", "Hoàn thành 28/11",
                [
                    new("Thu thập dữ liệu sử dụng điện", true, "Lê Thu Hà", 2),
                    new("Tổng hợp yêu cầu đề tài", true, "Nguyễn Minh Anh", 2)
                ]),
                new("Phân tích và đề xuất", "Hạn 15/12/2026",
                [
                    new("Phân loại dữ liệu tiêu thụ", true, "Nguyễn Minh Anh", 3),
                    new("Xây dựng đề xuất tiết kiệm", false, "Phạm Quốc Bảo", 3),
                    new("Chuẩn bị báo cáo nhóm", false, "Lê Thu Hà", 2)
                ])
            ])
    ];

    private void OnTopicsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.NewItems is not null)
        {
            foreach (TeacherProjectTopic topic in args.NewItems)
            {
                if (_observedTopics.Add(topic))
                    topic.PropertyChanged += OnTopicPropertyChanged;
            }
        }
        if (args.OldItems is not null)
        {
            foreach (TeacherProjectTopic topic in args.OldItems)
            {
                if (_observedTopics.Remove(topic))
                    topic.PropertyChanged -= OnTopicPropertyChanged;
            }
        }
        RefreshTopics();
    }

    private void OnTopicPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(TeacherProjectTopic.IsOpen))
            RefreshTopics();
    }

    private void RefreshTopics()
    {
        var storedTopics = _topics.ToHashSet();
        foreach (var topic in storedTopics)
        {
            if (_observedTopics.Add(topic))
                topic.PropertyChanged += OnTopicPropertyChanged;
        }
        foreach (var topic in _observedTopics.Except(storedTopics).ToArray())
        {
            _observedTopics.Remove(topic);
            topic.PropertyChanged -= OnTopicPropertyChanged;
        }

        var existing = SelectedTopic;
        var topics = _topics
            .Where(topic => topic.ClassName.Equals(PreviewClassName, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        AvailableTopics.Clear();
        foreach (var topic in topics)
            AvailableTopics.Add(topic);
        if (existing is null || !AvailableTopics.Contains(existing))
            SelectedTopic = AvailableTopics.FirstOrDefault();
        else
            RefreshMyTeams();
        OnPropertyChanged(nameof(HasTopics));
        OnPropertyChanged(nameof(HasNoTopics));
    }

    private void RefreshMemberOptions()
    {
        MemberOptions.Clear();
        if (SelectedTopic is null)
            return;

        var classRecord = SchoolClassesViewModel.ScheduleRecords.FirstOrDefault(record =>
            record.Name.Equals(SelectedTopic.ClassName, StringComparison.OrdinalIgnoreCase));
        if (classRecord is null)
            return;

        foreach (var student in classRecord.Students)
        {
            var isLeader = student.StudentCode.Equals(PreviewStudentCode, StringComparison.OrdinalIgnoreCase);
            MemberOptions.Add(new StudentProjectMemberOption(student.StudentCode, student.Name, isLeader));
        }

        foreach (var option in MemberOptions)
            option.PropertyChanged += OnMemberOptionChanged;

        OnPropertyChanged(nameof(CanSubmitTeam));
        OnPropertyChanged(nameof(SelectedMemberCount));
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnMemberOptionChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(StudentProjectMemberOption.IsSelected))
        {
            OnPropertyChanged(nameof(CanSubmitTeam));
            OnPropertyChanged(nameof(SelectedMemberCount));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void RefreshMyTeams()
    {
        MyTeams.Clear();
        if (SelectedTopic is null)
        {
            OnPropertyChanged(nameof(HasMyTeams));
            OnPropertyChanged(nameof(HasNoMyTeams));
            return;
        }
        foreach (var team in SelectedTopic.Teams.Where(team =>
                     team.Members.Any(member => member.StudentCode == PreviewStudentCode)))
        {
            MyTeams.Add(team);
        }
        OnPropertyChanged(nameof(HasMyTeams));
        OnPropertyChanged(nameof(HasNoMyTeams));
    }

    private void SubmitTeam()
    {
        var topic = SelectedTopic;
        if (topic is null || !topic.IsOpen)
        {
            StatusMessage = "Đề tài hiện không nhận đăng ký nhóm.";
            return;
        }

        var selectedMembers = MemberOptions
            .Where(option => option.IsSelected)
            .Select(option => new TeacherProjectMember(option.StudentCode, option.Name, option.IsLeader))
            .ToArray();
        if (selectedMembers.Length == 0 || selectedMembers.Length > topic.MaxTeamSize)
        {
            StatusMessage = $"Nhóm cần có từ 1 đến {topic.MaxTeamSize} thành viên.";
            return;
        }
        if (topic.Teams.Any(team =>
                team.Status == TeacherProjectTeamStatus.Approved &&
                team.Members.Any(member => selectedMembers.Any(candidate => candidate.StudentCode == member.StudentCode))))
        {
            StatusMessage = "Một hoặc nhiều thành viên đã thuộc nhóm được duyệt cho đề tài này.";
            return;
        }
        if (selectedMembers.All(member => member.StudentCode != PreviewStudentCode))
        {
            StatusMessage = "Bạn phải là thành viên của nhóm đăng ký.";
            return;
        }
        if (topic.Teams.Any(team =>
                team.Status != TeacherProjectTeamStatus.Rejected &&
                team.Members.Any(member => member.StudentCode == PreviewStudentCode)))
        {
            StatusMessage = "Bạn đã có nhóm đang chờ duyệt hoặc đã được duyệt cho đề tài này.";
            return;
        }
        if (selectedMembers.Any(member => topic.Teams.Any(team =>
                team.Status != TeacherProjectTeamStatus.Rejected &&
                team.Members.Any(existing => existing.StudentCode == member.StudentCode))))
        {
            StatusMessage = "Một hoặc nhiều thành viên đã tham gia nhóm khác đang hoạt động ở đề tài này.";
            return;
        }

        var leader = selectedMembers.First(member => member.StudentCode == PreviewStudentCode);
        var team = new TeacherProjectTeam(
            $"TEAM-{Guid.NewGuid():N}",
            leader.StudentCode,
            leader.Name,
            selectedMembers,
            DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
        topic.Teams.Add(team);
        MyTeams.Add(team);
        OnPropertyChanged(nameof(HasMyTeams));
        OnPropertyChanged(nameof(HasNoMyTeams));
        StatusMessage = $"Đã trình nhóm {selectedMembers.Length}/{topic.MaxTeamSize} thành viên cho giảng viên duyệt.";
        OnPropertyChanged(nameof(CanSubmitTeam));
        CommandManager.InvalidateRequerySuggested();
    }
}
