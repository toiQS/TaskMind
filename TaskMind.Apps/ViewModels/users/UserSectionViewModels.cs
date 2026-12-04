using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserOverviewViewModel : ViewModelBase
{
    public UserOverviewViewModel()
    {
        Metrics =
        [
            new("Kinh nghiệm", "3", "1 đào tạo · 2 doanh nghiệp"),
            new("Kỹ năng", "8", "5 kỹ năng đã xác nhận"),
            new("Việc làm phù hợp", "6", "3 mới trong tuần"),
            new("Đánh giá trung bình", "4.6/5", "Từ 5 đánh giá")
        ];
        Activities =
        [
            "Đã cập nhật kỹ năng .NET",
            "Ứng tuyển Junior .NET Developer",
            "Nhận đánh giá mới từ quản lý dự án",
            "Hoàn thành bài kiểm tra SQL"
        ];
    }

    public ObservableCollection<UserMetric> Metrics { get; }
    public ObservableCollection<string> Activities { get; }
}

public sealed record UserMetric(string Title, string Value, string Caption);

public sealed class UserProfileViewModel : ViewModelBase
{
    public string FullName { get; set; } = "Nguyễn Minh Anh";
    public string Email { get; set; } = "minhanh@taskmind.vn";
    public string Phone { get; set; } = "0901 234 567";
    public string Address { get; set; } = "TP. Hồ Chí Minh";
    public string Headline { get; set; } = ".NET Developer";
    public string Summary { get; set; } = "Yêu thích phát triển phần mềm, có kinh nghiệm WPF, API và cơ sở dữ liệu.";
}

public sealed class UserExperienceViewModel : ViewModelBase
{
    public UserExperienceViewModel()
    {
        Experiences =
        [
            new("Quá trình đào tạo", "Trường Công nghệ TaskMind", "Học viên CNTT", "09/2023", "06/2026",
                "Học lập trình, cơ sở dữ liệu, thiết kế phần mềm và thực hành dự án.", true),
            new("Thực tập sinh .NET", "GreenTech", "Thực tập sinh", "01/2026", "06/2026",
                "Phát triển API, viết kiểm thử và hỗ trợ bảo trì hệ thống.", false),
            new("Junior Developer", "TaskMind Studio", "Nhân viên bán thời gian", "07/2026", "nay",
                "Xây dựng ứng dụng WPF, tối ưu nghiệp vụ và phối hợp thành viên.", false)
        ];
    }

    public ObservableCollection<UserExperience> Experiences { get; }
}

public sealed class UserSkillsViewModel : ViewModelBase
{
    public UserSkillsViewModel()
    {
        Skills =
        [
            new("C#", "Lập trình", 4),
            new(".NET", "Lập trình", 4, "C#"),
            new("WPF", "Giao diện", 3, ".NET"),
            new("SQL", "Dữ liệu", 3),
            new("REST API", "Kiến trúc", 3, ".NET"),
            new("UI/UX", "Thiết kế", 3),
            new("Phân tích yêu cầu", "Nghiệp vụ", 4),
            new("Làm việc nhóm", "Kỹ năng mềm", 5)
        ];
        KnowledgeTree = BuildKnowledgeTree(Skills);
        RequestExamCommand = new RelayCommand(_ => ExamStatus = "Bài kiểm tra đã gửi tới quản trị hệ thống.");
    }

    public ObservableCollection<UserSkill> Skills { get; }
    public ObservableCollection<UserSkillTreeNode> KnowledgeTree { get; }
    public RelayCommand RequestExamCommand { get; }
    private string _examStatus = "Chọn kỹ năng và làm bài kiểm tra để gửi yêu cầu nâng cấp.";
    public string ExamStatus
    {
        get => _examStatus;
        set => SetProperty(ref _examStatus, value);
    }

    private static ObservableCollection<UserSkillTreeNode> BuildKnowledgeTree(
        IEnumerable<UserSkill> skills)
    {
        var root = new UserSkillTreeNode("Kỹ năng cá nhân");
        var skillNodes = skills.ToDictionary(
            skill => skill.Name,
            skill => new UserSkillTreeNode(skill.Name, skill.LevelLabel),
            StringComparer.OrdinalIgnoreCase);
        var categories = new Dictionary<string, UserSkillTreeNode>(StringComparer.OrdinalIgnoreCase);

        foreach (var skill in skills)
        {
            var node = skillNodes[skill.Name];
            if (skill.ParentName.Length > 0 && skillNodes.TryGetValue(skill.ParentName, out var parent))
            {
                parent.Children.Add(node);
                continue;
            }

            if (!categories.TryGetValue(skill.Category, out var category))
            {
                category = new UserSkillTreeNode(skill.Category);
                categories.Add(skill.Category, category);
                root.Children.Add(category);
            }
            category.Children.Add(node);
        }

        return [root];
    }
}

public sealed class UserJobsViewModel : ViewModelBase
{
    private string _searchText = string.Empty;
    private string _jobType = "Tất cả hình thức";
    private string _location = "Tất cả địa điểm";
    private string _selectedIndustry = "Tất cả ngành nghề";
    private string _experienceLevel = "Tất cả kinh nghiệm";
    private UserJob? _selectedJob;
    private ICollectionView _jobsView = null!;

    public UserJobsViewModel()
    {
        Jobs =
        [
            new("Junior .NET Developer", "GreenTech", "TP. Hồ Chí Minh", "Toàn thời gian", "Công nghệ thông tin", "1–2 năm",
                "Phát triển API, ứng dụng nội bộ và tích hợp hệ thống.", "C# .NET; SQL; 1 năm kinh nghiệm",
                "hr.greentech@taskmind.vn", "12/12/2026"),
            new("Thực tập sinh UI/UX", "TaskMind Studio", "Từ xa", "Thực tập", "Thiết kế", "Chưa yêu cầu",
                "Thiết kế wireframe, prototype và kiểm tra trải nghiệm người dùng.", "Figma; tư duy giao diện",
                "hr@taskmindstudio.vn", "18/12/2026"),
            new("Data Analyst Intern", "Công ty Dữ liệu Việt", "Hà Nội", "Thực tập", "Phân tích dữ liệu", "Dưới 1 năm",
                "Làm sạch dữ liệu và xây dựng báo cáo phân tích.", "SQL; Excel; thống kê cơ bản",
                "career@datalab.vn", "22/12/2026")
        ];
        _selectedJob = Jobs.FirstOrDefault();
        _jobsView = CollectionViewSource.GetDefaultView(Jobs);
        _jobsView.Filter = FilterJobs;
        ApplyCommand = new RelayCommand(_ => ApplyStatus = $"Đã ghi nhận ứng tuyển tại {_selectedJob?.Company}.",
            _ => _selectedJob is not null);
        OpenConversationCommand = new RelayCommand(_ =>
            ConversationStatus = $"Đã mở kênh liên hệ với {_selectedJob?.Company}.",
            _ => _selectedJob is not null);
        JobSelectedCommand = new RelayCommand(job =>
        {
            if (job is UserJob selected)
                SelectedJob = selected;
        });
    }

    public ObservableCollection<UserJob> Jobs { get; }
    public ICollectionView JobsView => _jobsView;
    public RelayCommand ApplyCommand { get; }
    public RelayCommand OpenConversationCommand { get; }
    public RelayCommand JobSelectedCommand { get; }
    public IReadOnlyList<string> JobTypes { get; } =
        ["Tất cả hình thức", "Toàn thời gian", "Bán thời gian", "Thực tập"];
    public IReadOnlyList<string> Locations { get; } =
        ["Tất cả địa điểm", "TP. Hồ Chí Minh", "Hà Nội", "Từ xa"];
    public IReadOnlyList<string> Industries { get; } =
        ["Tất cả ngành nghề", "Công nghệ thông tin", "Thiết kế", "Phân tích dữ liệu"];
    public IReadOnlyList<string> ExperienceLevels { get; } =
        ["Tất cả kinh nghiệm", "Chưa yêu cầu", "Dưới 1 năm", "1–2 năm", "Trên 2 năm"];

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                _jobsView.Refresh();
        }
    }
    public string JobType
    {
        get => _jobType;
        set
        {
            if (SetProperty(ref _jobType, value))
                _jobsView.Refresh();
        }
    }
    public string Location
    {
        get => _location;
        set
        {
            if (SetProperty(ref _location, value))
                _jobsView.Refresh();
        }
    }
    public string SelectedIndustry
    {
        get => _selectedIndustry;
        set
        {
            if (SetProperty(ref _selectedIndustry, value))
                _jobsView.Refresh();
        }
    }
    public string ExperienceLevel
    {
        get => _experienceLevel;
        set
        {
            if (SetProperty(ref _experienceLevel, value))
                _jobsView.Refresh();
        }
    }
    public UserJob? SelectedJob
    {
        get => _selectedJob;
        set
        {
            if (SetProperty(ref _selectedJob, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    private string _applyStatus = string.Empty;
    public string ApplyStatus
    {
        get => _applyStatus;
        set => SetProperty(ref _applyStatus, value);
    }
    private string _conversationStatus = string.Empty;
    public string ConversationStatus
    {
        get => _conversationStatus;
        set => SetProperty(ref _conversationStatus, value);
    }

    private bool FilterJobs(object item)
    {
        if (item is not UserJob job)
            return false;
        return (JobType == "Tất cả hình thức" || job.JobType == JobType)
            && (Location == "Tất cả địa điểm" || job.Location == Location)
            && (SelectedIndustry == "Tất cả ngành nghề" || job.Industry == SelectedIndustry)
            && (ExperienceLevel == "Tất cả kinh nghiệm" || job.ExperienceLevel == ExperienceLevel)
            && (string.IsNullOrWhiteSpace(SearchText)
                || job.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || job.Company.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || job.Industry.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class UserReviewsViewModel : ViewModelBase
{
    private string _reviewTab = "Sent";
    private UserColleague? _selectedColleague;
    private string _reviewComment = string.Empty;
    private int _reviewScore = 5;

    public UserReviewsViewModel()
    {
        SentReviews =
        [
            new("Trần Quốc Bảo", "Thành viên nhóm", "GreenTech", "Junior Developer",
                "Chủ động hỗ trợ kỹ thuật và hoàn thành nhiệm vụ đúng hạn.", 5, true),
            new("Võ Ngọc Mai", "Thành viên nhóm", "TaskMind Studio", "UI/UX Designer",
                "Có tư duy giao diện tốt và phối hợp rõ ràng.", 4, true)
        ];
        ReceivedReviews =
        [
            new("Cô Minh", "Giảng viên", "Trường Công nghệ TaskMind", "Giảng viên hướng dẫn",
                "Có nền tảng tốt và chủ động tìm hiểu thêm.", 5, false),
            new("Phạm Quốc Bảo", "Quản lý dự án", "GreenTech", "Project Lead",
                "Xử lý dữ liệu cẩn thận và phối hợp hiệu quả.", 5, false)
        ];
        Colleagues =
        [
            new("Trần Quốc Bảo", "Thành viên nhóm", "GreenTech", "Junior Developer"),
            new("Võ Ngọc Mai", "Thành viên nhóm", "TaskMind Studio", "UI/UX Designer"),
            new("Phạm Quốc Bảo", "Quản lý dự án", "GreenTech", "Project Lead")
        ];
        _selectedColleague = Colleagues[0];
        CreateReviewCommand = new RelayCommand(_ => CreateReview(), _ => CanCreateReview);
        SelectTabCommand = new RelayCommand(tab =>
        {
            if (tab is string value)
            {
                _reviewTab = value;
                OnPropertyChanged(nameof(IsSentSelected));
                OnPropertyChanged(nameof(IsReceivedSelected));
            }
        });
    }

    public ObservableCollection<UserReview> SentReviews { get; }
    public ObservableCollection<UserReview> ReceivedReviews { get; }
    public ObservableCollection<UserColleague> Colleagues { get; }
    public RelayCommand SelectTabCommand { get; }
    public RelayCommand CreateReviewCommand { get; }
    public bool IsSentSelected => _reviewTab == "Sent";
    public bool IsReceivedSelected => _reviewTab == "Received";
    private string _createStatus = string.Empty;
    public string CreateStatus
    {
        get => _createStatus;
        private set => SetProperty(ref _createStatus, value);
    }
    public UserColleague? SelectedColleague
    {
        get => _selectedColleague;
        set
        {
            if (SetProperty(ref _selectedColleague, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public string ReviewComment
    {
        get => _reviewComment;
        set
        {
            if (SetProperty(ref _reviewComment, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public int ReviewScore
    {
        get => _reviewScore;
        set
        {
            if (SetProperty(ref _reviewScore, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public IReadOnlyList<int> ReviewScores { get; } = [1, 2, 3, 4, 5];

    private bool CanCreateReview =>
        SelectedColleague is not null &&
        !string.IsNullOrWhiteSpace(ReviewComment) &&
        ReviewScore is >= 1 and <= 5;

    private void CreateReview()
    {
        if (!CanCreateReview || SelectedColleague is not { } colleague)
            return;

        SentReviews.Add(new UserReview(
            colleague.Name,
            colleague.Role,
            colleague.Company,
            colleague.Position,
            ReviewComment.Trim(),
            ReviewScore,
            true));
        ReviewComment = string.Empty;
        CreateStatus = $"Đã tạo đánh giá cho {colleague.Name}.";
        CommandManager.InvalidateRequerySuggested();
    }
}

public sealed class UserConversationsViewModel : ViewModelBase
{
    private UserConversation? _selectedConversation;
    private string _messageText = string.Empty;
    private string _selectedTab = "Messages";

    public UserConversationsViewModel()
    {
        Conversations =
        [
            new("GreenTech - Tuyển dụng", "Liên hệ với doanh nghiệp",
                [new("Nguyễn Minh Anh", "Người dùng"), new("Lê Thanh Hà", "Nhà tuyển dụng")],
                [new("Lê Thanh Hà", "Hồ sơ của bạn đã được tiếp nhận.", DateTime.Today.AddHours(9))]),
            new("Nhóm dự án TaskMind", "Trao đổi cộng đồng",
                [new("Nguyễn Minh Anh", "Người dùng"), new("Trần Quốc Bảo", "Người dùng")],
                [new("Trần Quốc Bảo", "Bản demo đã sẵn sàng để xem.", DateTime.Today.AddHours(10))])
        ];
        _selectedConversation = Conversations.FirstOrDefault();
        SendMessageCommand = new RelayCommand(_ =>
        {
            if (SelectedConversation is null || string.IsNullOrWhiteSpace(MessageText))
                return;
            SelectedConversation.Messages.Add(new("Bạn", MessageText.Trim(), DateTime.Now));
            MessageText = string.Empty;
        }, _ => !string.IsNullOrWhiteSpace(MessageText));
        SelectConversationCommand = new RelayCommand(conversation =>
        {
            if (conversation is UserConversation selected && Conversations.Contains(selected))
                SelectedConversation = selected;
        });
        SelectTabCommand = new RelayCommand(tab =>
        {
            if (tab is string value)
            {
                _selectedTab = value;
                OnPropertyChanged(nameof(IsMessagesSelected));
                OnPropertyChanged(nameof(IsMembersSelected));
            }
        });
    }

    public ObservableCollection<UserConversation> Conversations { get; }
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand SelectTabCommand { get; }
    public RelayCommand SelectConversationCommand { get; }
    public bool IsMessagesSelected => _selectedTab == "Messages";
    public bool IsMembersSelected => _selectedTab == "Members";
    public UserConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
                OnPropertyChanged(nameof(HasSelectedConversation));
        }
    }
    public bool HasSelectedConversation => SelectedConversation is not null;
    public string MessageText
    {
        get => _messageText;
        set => SetProperty(ref _messageText, value);
    }
}
