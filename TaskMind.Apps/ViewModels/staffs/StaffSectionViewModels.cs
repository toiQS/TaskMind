using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffOverviewViewModel : ViewModelBase
{
    public StaffOverviewViewModel()
    {
        Metrics =
        [
            new("Dự án tham gia", "4", "2 dự án có cập nhật mới", "D"),
            new("Đơn ứng tuyển", "3", "1 đơn đang được xem xét", "U"),
            new("Hội thoại chưa đọc", "5", "Từ các nhóm làm việc", "H"),
            new("Lời mời dự án", "2", "Đang chờ phản hồi", "M")
        ];
        Activities =
        [
            new("Dự án GreenTech", "Nhóm vừa cập nhật tiến độ dự án.", "Cập nhật mới", "12 phút trước"),
            new("Đơn ứng tuyển", "Backend Developer · Hồ sơ đang được xem.", "Đang xử lý", "Hôm nay"),
            new("Lời mời tham gia dự án", "Ứng dụng quản lý lớp học.", "Chờ phản hồi", "Hôm nay")
        ];
    }

    public ObservableCollection<StaffOverviewMetric> Metrics { get; }
    public ObservableCollection<StaffActivity> Activities { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

public sealed class StaffProjectsViewModel : ViewModelBase
{
    public StaffProjectsViewModel(StaffUserContext? currentUser = null)
    {
        CurrentUser = currentUser ?? new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Quản lý dự án",
            StaffPositionLevel.Manager,
            "Công ty GreenTech");
        Projects =
        [
            new("PRJ-001", "Nền tảng GreenTech", "Phát triển giải pháp quản lý năng lượng xanh.",
                "Quản lý dự án", "Đang thực hiện", "Cập nhật 12 phút trước", 68,
                [
                    new("Nguyễn Hoàng Yến", "Quản lý dự án", "Y"),
                    new("Lê Minh Khang", "Kỹ sư phần mềm", "K"),
                    new("Phạm Quốc Bảo", "Thiết kế sản phẩm", "B")
                ],
                [
                    new("Khảo sát & phạm vi", "28/11/2026",
                    [
                        new("gt-r1", "Thu thập phạm vi nghiệp vụ", 5, true, "Nguyễn Hoàng Yến"),
                        new("gt-r2", "Chốt tiêu chí nghiệm thu", 5, true, "Nguyễn Hoàng Yến"),
                        new("gt-r3", "Lập kế hoạch triển khai", 5, true, "Nguyễn Hoàng Yến")
                    ]),
                    new("Phát triển tính năng", "Cập nhật hôm nay",
                    [
                        new("gt-r4", "Xây dựng API theo dõi năng lượng", 10, true, "Lê Minh Khang"),
                        new("gt-r5", "Thiết kế dashboard tiêu thụ", 8, true, "Phạm Quốc Bảo"),
                        new("gt-r6", "Cảnh báo khi vượt ngưỡng", 4, false, "Lê Minh Khang"),
                        new("gt-r7", "Tích hợp biểu đồ dữ liệu", 3, false, "Phạm Quốc Bảo")
                    ]),
                    new("Kiểm thử tích hợp", "Dự kiến 08/12/2026",
                    [
                        new("gt-r8", "Kiểm thử tải dữ liệu", 1, true, "Võ Ngọc Mai"),
                        new("gt-r9", "Kiểm thử phân quyền", 4, false, "Võ Ngọc Mai")
                    ]),
                    new("Phát hành", "Dự kiến 15/12/2026",
                    [
                        new("gt-r10", "Chuẩn bị môi trường sản phẩm", 2, false, "Nguyễn Hoàng Yến"),
                        new("gt-r11", "Theo dõi sau phát hành", 3, false, "Nguyễn Hoàng Yến")
                    ])
                ],
                CreateEnvironments("greentech")),
            new("PRJ-002", "Ứng dụng quản lý lớp học", "Xây dựng công cụ phối hợp cho lớp học.",
                "Thành viên · Kỹ sư phần mềm", "Đang thực hiện", "Cập nhật hôm qua", 42,
                [
                    new("Trần Minh Phúc", "Quản lý dự án", "P"),
                    new("Nguyễn Hoàng Yến", "Kỹ sư phần mềm", "Y")
                ],
                [
                    new("Phân tích yêu cầu", "25/11/2026",
                    [
                        new("class-r1", "Hoàn thiện luồng nghiệp vụ lớp học", 5, true, "Trần Minh Phúc")
                    ]),
                    new("Phát triển ứng dụng", "Cập nhật hôm qua",
                    [
                        new("class-r2", "Xây dựng màn hình quản lý lớp", 8, true, "Nguyễn Hoàng Yến"),
                        new("class-r3", "Tạo chức năng điểm danh", 8, true, "Trần Minh Phúc"),
                        new("class-r4", "Kết nối thông báo", 10, false, "Nguyễn Hoàng Yến"),
                        new("class-r5", "Phân quyền giáo viên", 8, false, "Trần Minh Phúc"),
                        new("class-r6", "Xuất báo cáo lớp", 6, false, "Nguyễn Hoàng Yến")
                    ]),
                    new("Kiểm thử người dùng", "Dự kiến 12/12/2026",
                    [
                        new("class-r7", "Kiểm thử trải nghiệm trên thiết bị di động", 5, false, "Nguyễn Hoàng Yến")
                    ])
                ],
                CreateEnvironments("classroom")),
            new("PRJ-003", "Cổng thông tin nội bộ", "Tối ưu trải nghiệm và luồng thông tin nhân sự.",
                "Cộng tác viên", "Đang chờ", "Cập nhật 2 ngày trước", 15,
                [
                    new("Đặng Gia Hân", "Quản lý sản phẩm", "H"),
                    new("Nguyễn Hoàng Yến", "Cộng tác viên", "Y")
                ],
                [
                    new("Khởi tạo dự án", "Cập nhật 2 ngày trước",
                    [
                        new("portal-r1", "Thống nhất mục tiêu dự án", 3, true, "Đặng Gia Hân"),
                        new("portal-r2", "Lập danh sách yêu cầu còn lại", 10, false, "Đặng Gia Hân"),
                        new("portal-r3", "Xác định nhóm người dùng", 5, false, "Nguyễn Hoàng Yến")
                    ]),
                    new("Thiết kế trải nghiệm", "Chưa lên lịch",
                    [
                        new("portal-r4", "Thiết kế luồng tra cứu thông tin", 1, false, "Đặng Gia Hân")
                    ]),
                    new("Triển khai", "Chưa lên lịch",
                    [
                        new("portal-r5", "Xây dựng trang thông tin nội bộ", 1, false, "Nguyễn Hoàng Yến")
                    ])
                ],
                CreateEnvironments("portal"))
        ];
        OpenProjectCommand = new RelayCommand(OpenProject);
    }

    public ObservableCollection<StaffProject> Projects { get; }
    public StaffUserContext CurrentUser { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · TƯƠNG ỨNG DANH SÁCH DỰ ÁN VÀ THÀNH VIÊN";
    public RelayCommand OpenProjectCommand { get; }

    public event Action<StaffProject, StaffUserContext>? ProjectOpenRequested;

    private void OpenProject(object? parameter)
    {
        if (parameter is not StaffProject project)
            throw new ArgumentException("Dự án cần mở không hợp lệ.", nameof(parameter));

        ProjectOpenRequested?.Invoke(project, CurrentUser);
    }

    public void UpdateProject(StaffProject updatedProject)
    {
        ArgumentNullException.ThrowIfNull(updatedProject);
        var existingProject = Projects.FirstOrDefault(project => project.Id == updatedProject.Id);
        if (existingProject is null)
            throw new InvalidOperationException($"Không tìm thấy dự án {updatedProject.Id}.");

        Projects[Projects.IndexOf(existingProject)] = updatedProject;
    }

    private static IReadOnlyList<StaffProjectEnvironment> CreateEnvironments(string projectKey) =>
    [
        new("dev", "Môi trường Dev", GetSourcePath(projectKey, "dev"),
            [
                new($"src/{projectKey}/ProjectOverviewViewModel.cs", "M", 8, 2,
                [
                    new("context", "24", "24", "public sealed class ProjectOverviewViewModel"),
                    new("deletion", "25", "", "    private string _status = \"Draft\";"),
                    new("addition", "", "25", "    private string _status = \"InProgress\";"),
                    new("context", "26", "26", "    public string Status => _status;"),
                    new("addition", "", "27", "    public int ProgressPercent => 68;"),
                    new("addition", "", "28", "    public string UpdatedAt => \"12 phút trước\";")
                ])
            ],
            [
                new("Lê Minh Khang", "Cập nhật luồng xử lý dự án", "10:42 hôm nay", 2),
                new("Phạm Quốc Bảo", "Thêm giao diện thành viên", "Hôm qua, 16:20", 1)
            ],
            [
                "[10:42:18] [INFO] Dev workspace khởi động.",
                "[10:42:21] [INFO] Đã tải cấu hình phát triển.",
                "[10:43:02] [INFO] Hot reload hoàn tất."
            ]),
        new("test", "Môi trường Test", GetSourcePath(projectKey, "test"),
            [
                new($"tests/{projectKey}/ProjectWorkflowTests.cs", "A", 6, 0,
                [
                    new("addition", "", "1", "public sealed class ProjectWorkflowTests"),
                    new("addition", "", "2", "{"),
                    new("addition", "", "3", "    [TestMethod]"),
                    new("addition", "", "4", "    public void ProjectProgress_IsWithinRange()"),
                    new("addition", "", "5", "    {"),
                    new("addition", "", "6", "        Assert.IsTrue(progress is >= 0 and <= 100);")
                ])
            ],
            [
                new("CI Runner", "Bắt đầu bộ kiểm thử tích hợp", "10:35 hôm nay", 1),
                new("CI Runner", "24 kiểm thử thành công, 0 thất bại", "10:38 hôm nay", 1)
            ],
            [
                "[10:35:10] [INFO] Test pipeline bắt đầu.",
                "[10:37:54] [PASS] 24 tests passed.",
                "[10:38:01] [INFO] Test coverage: 86%."
            ]),
        new("production", "Môi trường Sản phẩm", GetSourcePath(projectKey, "production"),
            [
                new($"deploy/{projectKey}/release.yml", "M", 4, 1,
                [
                    new("context", "8", "8", "name: Deploy production"),
                    new("deletion", "9", "", "  replicas: 2"),
                    new("addition", "", "9", "  replicas: 3"),
                    new("addition", "", "10", "  healthCheck: enabled"),
                    new("addition", "", "11", "  rollingUpdate: true")
                ])
            ],
            [
                new("Nguyễn Hoàng Yến", "Phê duyệt kế hoạch phát hành", "Hôm qua, 17:20", 1),
                new("Release Bot", "Phiên bản 1.4.0 đã được triển khai", "Hôm qua, 17:45", 1)
            ],
            [
                "[17:42:12] [INFO] Bắt đầu triển khai phiên bản 1.4.0.",
                "[17:44:38] [PASS] Health check passed.",
                "[17:45:00] [INFO] Deployment completed."
            ])
    ];

    private static string GetSourcePath(string projectKey, string environmentKey) =>
        Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
            "TaskMind",
            "Projects",
            projectKey,
            environmentKey);
}

public sealed class StaffRecruitmentViewModel : ViewModelBase
{
    private StaffRecruitmentCandidateApplication? _selectedCandidateApplication;
    private string _statusMessage = string.Empty;

    public StaffRecruitmentViewModel(StaffUserContext? currentUser = null)
    {
        CurrentUser = currentUser ?? new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Quản lý dự án",
            StaffPositionLevel.Manager,
            "Công ty GreenTech");
        if (!Enum.IsDefined(CurrentUser.PositionLevel))
            throw new ArgumentOutOfRangeException(nameof(currentUser), "Cấp bậc nhân sự không được hỗ trợ.");

        CandidateApplications = CanManageRecruitment
            ? new ObservableCollection<StaffRecruitmentCandidateApplication>(CreateCandidateApplications())
            : [];
        _selectedCandidateApplication = CandidateApplications.FirstOrDefault();
        MarkUnderReviewCommand = new RelayCommand(_ => TransitionSelectedApplication("UnderReview"));
        ShortlistCommand = new RelayCommand(_ => TransitionSelectedApplication("Shortlisted"));
        AcceptCommand = new RelayCommand(_ => TransitionSelectedApplication("Accepted"));
        RejectCommand = new RelayCommand(_ => TransitionSelectedApplication("Rejected"));
        InviteSuccessfulApplicantCommand = new RelayCommand(_ => InviteSuccessfulApplicant());
    }

    public ObservableCollection<StaffRecruitmentCandidateApplication> CandidateApplications { get; }
    public StaffUserContext CurrentUser { get; }
    public bool CanManageRecruitment => CurrentUser.CanManageRecruitment;
    public bool IsAccessDenied => !CanManageRecruitment;
    public string PageTitle => CanManageRecruitment ? "Quản trị tuyển dụng" : "Tuyển dụng";
    public int PendingCandidateCount => CandidateApplications.Count(application =>
        application.Status is "Submitted" or "UnderReview");
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public string AccessNotice => CanManageRecruitment
        ? $"Quản trị tuyển dụng được bật cho {CurrentUser.PositionTitle} (cấp Quản lý trở lên)."
        : "Chỉ nhân sự cấp Quản lý trở lên mới được xem và xử lý hồ sơ tuyển dụng.";

    public StaffRecruitmentCandidateApplication? SelectedCandidateApplication
    {
        get => _selectedCandidateApplication;
        set
        {
            if (!SetProperty(ref _selectedCandidateApplication, value))
                return;

            OnPropertyChanged(nameof(CanMarkUnderReview));
            OnPropertyChanged(nameof(CanShortlist));
            OnPropertyChanged(nameof(CanAccept));
            OnPropertyChanged(nameof(CanReject));
            OnPropertyChanged(nameof(CanInviteSuccessfulApplicant));
        }
    }

    public bool CanMarkUnderReview => CanManageRecruitment &&
        SelectedCandidateApplication?.Status == "Submitted";
    public bool CanShortlist => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: not ("Shortlisted" or "Accepted" or "Rejected") };
    public bool CanAccept => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: not ("Accepted" or "Rejected") };
    public bool CanReject => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: not ("Accepted" or "Rejected") };
    public bool CanInviteSuccessfulApplicant => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: "Accepted", IsInvited: false };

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
    public RelayCommand MarkUnderReviewCommand { get; }
    public RelayCommand ShortlistCommand { get; }
    public RelayCommand AcceptCommand { get; }
    public RelayCommand RejectCommand { get; }
    public RelayCommand InviteSuccessfulApplicantCommand { get; }

    private void TransitionSelectedApplication(string status)
    {
        EnsureCanManageRecruitment();
        if (SelectedCandidateApplication is not { } application)
            throw new InvalidOperationException("Chưa chọn hồ sơ ứng tuyển cần xử lý.");
        if (application.Status is "Accepted" or "Rejected")
        {
            StatusMessage = "Hồ sơ đã được xử lý hoàn tất và không thể thay đổi.";
            return;
        }
        if (status is not ("UnderReview" or "Shortlisted" or "Accepted" or "Rejected"))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Quyết định tuyển dụng không được hỗ trợ.");

        var index = CandidateApplications.IndexOf(application);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy hồ sơ {application.Id}.");

        var updatedApplication = application with { Status = status };
        CandidateApplications[index] = updatedApplication;
        SelectedCandidateApplication = updatedApplication;
        OnPropertyChanged(nameof(PendingCandidateCount));
        StatusMessage = status switch
        {
            "UnderReview" => $"Đã chuyển hồ sơ {application.CandidateName} sang trạng thái đang xem xét trong bản xem trước.",
            "Shortlisted" => $"Đã đưa {application.CandidateName} vào vòng phỏng vấn trong bản xem trước.",
            "Accepted" => $"Đã chấp nhận hồ sơ {application.CandidateName} trong bản xem trước.",
            "Rejected" => $"Đã từ chối hồ sơ {application.CandidateName} trong bản xem trước.",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Quyết định tuyển dụng không được hỗ trợ.")
        };
    }

    private void InviteSuccessfulApplicant()
    {
        EnsureCanManageRecruitment();
        if (SelectedCandidateApplication is not { Status: "Accepted", IsInvited: false } application)
            throw new InvalidOperationException("Chỉ có thể mời ứng viên đã được chấp nhận và chưa gửi lời mời.");

        var index = CandidateApplications.IndexOf(application);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy hồ sơ {application.Id}.");

        var updatedApplication = application with { IsInvited = true };
        CandidateApplications[index] = updatedApplication;
        SelectedCandidateApplication = updatedApplication;
        StatusMessage = $"Đã ghi nhận lời mời gia nhập cho {application.CandidateName} trong bản xem trước.";
    }

    private void EnsureCanManageRecruitment()
    {
        if (!CanManageRecruitment)
            throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được quản trị tuyển dụng.");
    }

    private static StaffRecruitmentCandidateApplication[] CreateCandidateApplications() =>
    [
        new("APP-001", "Nguyễn Minh Anh", "minhanh.nguyen@example.com", "Product Designer",
            "Hôm nay, 09:14", "Submitted", "3 năm kinh nghiệm thiết kế sản phẩm.",
            "Figma · UX Research · Design System"),
        new("APP-002", "Trần Quốc Huy", "quochuy.tran@example.com", "Backend Developer",
            "Hôm nay, 08:42", "UnderReview", "5 năm phát triển dịch vụ .NET và hệ thống phân tán.",
            "C# · ASP.NET Core · PostgreSQL · Docker"),
        new("APP-003", "Lê Thu Hà", "thuha.le@example.com", "Product Designer",
            "Hôm qua, 15:30", "Shortlisted", "4 năm thiết kế ứng dụng web và di động.",
            "Figma · Prototyping · Accessibility"),
        new("APP-004", "Phạm Gia Bảo", "giabao.pham@example.com", "QA Engineer",
            "Hôm qua, 11:10", "Accepted", "2 năm kiểm thử tự động và kiểm thử API.",
            "Playwright · API Testing · SQL"),
        new("APP-005", "Võ Ngọc Mai", "ngocmai.vo@example.com", "Backend Developer",
            "02/12/2026, 16:20", "Rejected", "Kinh nghiệm phát triển ứng dụng doanh nghiệp.",
            "Java · Spring · MySQL")
    ];
}

public sealed class StaffConversationsViewModel : ViewModelBase
{
    private const string CurrentStaffId = "staff-yen";
    private readonly ObservableCollection<Conversation> _companyConversations;
    private readonly ConversationMessageViewCollection _selectedMessages;
    private Conversation? _selectedConversation;
    private string _messageText = string.Empty;
    private bool _isMembersPanelOpen;

    public StaffConversationsViewModel()
    {
        _companyConversations = ConversationStore.CompanyConversations;
        Conversations = [];
        _selectedMessages = new ConversationMessageViewCollection(CurrentStaffId);
        _companyConversations.CollectionChanged += OnCompanyConversationsChanged;
        RefreshConversations();
        SendMessageCommand = new RelayCommand(_ => SendMessage());
        ToggleMembersPanelCommand = new RelayCommand(_ => IsMembersPanelOpen = !IsMembersPanelOpen);
    }

    public ObservableCollection<Conversation> Conversations { get; }
    public ObservableCollection<ConversationMessageView> SelectedMessages => _selectedMessages;
    public Conversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            var previous = _selectedConversation;
            if (!SetProperty(ref _selectedConversation, value))
                return;

            if (previous is not null)
                previous.Messages.CollectionChanged -= OnSelectedMessagesChanged;
            if (value is not null)
                value.Messages.CollectionChanged += OnSelectedMessagesChanged;
            _selectedMessages.SetSource(value);
            OnPropertyChanged(nameof(HasMessages));
            OnPropertyChanged(nameof(HasNoMessages));
            OnPropertyChanged(nameof(SelectedMemberCount));
        }
    }

    public string MessageText
    {
        get => _messageText;
        set
        {
            if (SetProperty(ref _messageText, value))
                OnPropertyChanged(nameof(HasMessageText));
        }
    }

    public bool IsMembersPanelOpen
    {
        get => _isMembersPanelOpen;
        private set => SetProperty(ref _isMembersPanelOpen, value);
    }

    public bool HasMessages => SelectedConversation?.Messages.Count > 0;
    public bool HasNoMessages => !HasMessages;
    public bool HasMessageText => !string.IsNullOrWhiteSpace(MessageText);
    public int SelectedMemberCount => SelectedConversation?.Members.Count ?? 0;
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand ToggleMembersPanelCommand { get; }
    public string DataNotice => "HỘI THOẠI DÙNG CHUNG VỚI DOANH NGHIỆP · BẢN XEM TRƯỚC";

    private void OnCompanyConversationsChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        RefreshConversations();

    private void RefreshConversations()
    {
        var relevant = _companyConversations
            .Where(conversation => conversation.Members.Any(member => member.Id == CurrentStaffId))
            .ToArray();

        for (var index = 0; index < relevant.Length; index++)
        {
            var currentIndex = Conversations.IndexOf(relevant[index]);
            if (currentIndex < 0)
                Conversations.Insert(index, relevant[index]);
            else if (currentIndex != index)
                Conversations.Move(currentIndex, index);
        }

        while (Conversations.Count > relevant.Length)
            Conversations.RemoveAt(Conversations.Count - 1);

        if (SelectedConversation is null || !Conversations.Contains(SelectedConversation))
            SelectedConversation = Conversations.FirstOrDefault();
    }

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasMessages));
        OnPropertyChanged(nameof(HasNoMessages));
    }

    private void SendMessage()
    {
        if (SelectedConversation is not { } conversation)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;

        conversation.AddMessage(new ConversationMessage(
            CurrentStaffId, "Nguyễn Hoàng Yến", content, DateTime.Now.ToString("HH:mm")));
        MessageText = string.Empty;
    }
}

public sealed class StaffProfileViewModel : ViewModelBase
{
    public StaffProfileViewModel(StaffUserContext? currentUser = null)
    {
        currentUser ??= new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Quản lý dự án",
            StaffPositionLevel.Manager,
            "Công ty GreenTech");
        Fields =
        [
            new("Họ và tên", currentUser.Name),
            new("Email", currentUser.Email),
            new("Chức danh", currentUser.PositionTitle),
            new("Cấp bậc", currentUser.PositionLevelLabel),
            new("Doanh nghiệp", currentUser.CompanyName),
            new("Trạng thái tài khoản", "Đang hoạt động")
        ];
    }

    public ObservableCollection<StaffProfileField> Fields { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · TƯƠNG ỨNG HỒ SƠ CÁ NHÂN";
}
