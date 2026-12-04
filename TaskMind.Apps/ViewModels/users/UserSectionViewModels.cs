using System.Collections.ObjectModel;
using System.Collections.Specialized;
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
    private string _selectedSkillName = string.Empty;
    private string _selectedTargetLevel = string.Empty;
    private string _newSkillName = string.Empty;
    private string _newSkillCategory = string.Empty;
    private string _newSkillTargetLevel = string.Empty;
    private readonly HashSet<Guid> _processedSubmissions = [];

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
        _selectedSkillName = Skills[0].Name;
        SkillLevels = ["Mới bắt đầu", "Cơ bản", "Trung cấp", "Nâng cao", "Chuyên gia"];
        _selectedTargetLevel = SkillLevels[4];
        SkillCategories = ["Lập trình", "Giao diện", "Dữ liệu", "Kiến trúc", "Kỹ năng mềm", "Khác"];
        _newSkillCategory = SkillCategories[0];
        _newSkillTargetLevel = SkillLevels[0];
        RequestExamCommand = new RelayCommand(_ => RequestLevelUpAssessment());
        RequestNewSkillCommand = new RelayCommand(_ => RequestNewSkillAssessment());
        RequestReassessmentCommand = new RelayCommand(_ => RequestSkillReassessment());
        UserSkillAssessmentStore.Submissions.CollectionChanged += OnAssessmentSubmissionsChanged;
        foreach (var submission in UserSkillAssessmentStore.Submissions)
            ObserveAssessmentSubmission(submission);
    }

    public ObservableCollection<UserSkill> Skills { get; }
    public ObservableCollection<UserSkillTreeNode> KnowledgeTree { get; }
    public ObservableCollection<string> SkillCategories { get; }
    public ObservableCollection<string> SkillLevels { get; }
    public ObservableCollection<UserIndependentSkillRequest> IndependentRequests { get; } = [];
    public RelayCommand RequestExamCommand { get; }
    public RelayCommand RequestNewSkillCommand { get; }
    public RelayCommand RequestReassessmentCommand { get; }
    public bool HasIndependentRequests => IndependentRequests.Count > 0;
    public bool HasNoIndependentRequests => !HasIndependentRequests;
    public string SelectedSkillName
    {
        get => _selectedSkillName;
        set
        {
            if (!SetProperty(ref _selectedSkillName, value))
                return;

            var skill = Skills.FirstOrDefault(item =>
                string.Equals(item.Name, value, StringComparison.Ordinal));
            if (skill is not null && skill.Level < SkillLevels.Count)
                SelectedTargetLevel = SkillLevels[skill.Level];
            OnPropertyChanged(nameof(SelectedSkillLevel));
        }
    }
    public string SelectedSkillLevel => Skills.FirstOrDefault(item =>
        string.Equals(item.Name, SelectedSkillName, StringComparison.Ordinal))?.LevelLabel ?? string.Empty;
    public string SelectedTargetLevel
    {
        get => _selectedTargetLevel;
        set => SetProperty(ref _selectedTargetLevel, value);
    }
    public string NewSkillName
    {
        get => _newSkillName;
        set => SetProperty(ref _newSkillName, value);
    }
    public string NewSkillCategory
    {
        get => _newSkillCategory;
        set => SetProperty(ref _newSkillCategory, value);
    }
    public string NewSkillTargetLevel
    {
        get => _newSkillTargetLevel;
        set => SetProperty(ref _newSkillTargetLevel, value);
    }
    private string _examStatus = "Chọn kỹ năng và làm bài kiểm tra để gửi yêu cầu nâng cấp.";
    public string ExamStatus
    {
        get => _examStatus;
        set => SetProperty(ref _examStatus, value);
    }

    public event Action<UserSkillAssessmentRequest>? AssessmentRequested;

    private void RequestLevelUpAssessment()
    {
        var skill = Skills.FirstOrDefault(item =>
            string.Equals(item.Name, SelectedSkillName, StringComparison.Ordinal));
        if (skill is null)
        {
            ExamStatus = "Vui lòng chọn kỹ năng hợp lệ trong hồ sơ.";
            return;
        }

        if (skill.Level >= 5)
        {
            ExamStatus = "Kỹ năng đã ở cấp Chuyên gia, không thể nâng cấp thêm.";
            return;
        }

        var targetLevel = SkillLevels.IndexOf(SelectedTargetLevel) + 1;
        if (targetLevel <= skill.Level)
        {
            ExamStatus = $"Cấp độ yêu cầu phải cao hơn cấp hiện tại ({skill.LevelLabel}).";
            return;
        }
        StartAssessment(skill.Name, skill.Category, "Nâng cấp kỹ năng", targetLevel, skill.Level);
    }

    private void RequestNewSkillAssessment()
    {
        var name = NewSkillName.Trim();
        if (name.Length == 0)
        {
            ExamStatus = "Nhập tên kỹ năng muốn bổ sung.";
            return;
        }
        if (Skills.Any(skill => string.Equals(skill.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            ExamStatus = "Kỹ năng đã có trong hồ sơ hoặc đã gửi yêu cầu.";
            return;
        }
        if (!SkillCategories.Contains(NewSkillCategory, StringComparer.Ordinal))
        {
            ExamStatus = "Vui lòng chọn danh mục kỹ năng hợp lệ.";
            return;
        }

        if (IndependentRequests.Any(request =>
                request.Status is ("Đang làm bài" or "Chờ Admin chấm") &&
                string.Equals(request.SkillName, name, StringComparison.OrdinalIgnoreCase)))
        {
            ExamStatus = "Kỹ năng này đã có một bài kiểm tra đang xử lý.";
            return;
        }

        var targetLevel = SkillLevels.IndexOf(NewSkillTargetLevel) + 1;
        if (targetLevel < 1)
        {
            ExamStatus = "Vui lòng chọn cấp độ kỹ năng cần đánh giá.";
            return;
        }
        StartAssessment(name, NewSkillCategory, "Bổ sung kỹ năng", targetLevel, null);
        NewSkillName = string.Empty;
    }

    private void RequestSkillReassessment()
    {
        var skill = Skills.FirstOrDefault(item =>
            string.Equals(item.Name, SelectedSkillName, StringComparison.Ordinal));
        if (skill is null)
        {
            ExamStatus = "Vui lòng chọn kỹ năng hợp lệ trong hồ sơ.";
            return;
        }
        if (IndependentRequests.Any(request =>
                request.Status is ("Đang làm bài" or "Chờ Admin chấm") &&
                string.Equals(request.SkillName, skill.Name, StringComparison.OrdinalIgnoreCase)))
        {
            ExamStatus = "Kỹ năng này đã có một bài kiểm tra đang xử lý.";
            return;
        }

        var index = Skills.IndexOf(skill);
        Skills[index] = skill with { IsLevelHidden = true };
        RefreshKnowledgeTree();
        StartAssessment(skill.Name, skill.Category, "Đánh giá lại", skill.Level, skill.Level);
    }

    private void StartAssessment(
        string skillName,
        string category,
        string requestType,
        int targetLevel,
        int? currentLevel)
    {
        if (IndependentRequests.Any(request =>
                request.Status is ("Đang làm bài" or "Chờ Admin chấm") &&
                string.Equals(request.SkillName, skillName, StringComparison.OrdinalIgnoreCase)))
        {
            ExamStatus = "Kỹ năng này đã có một bài kiểm tra đang xử lý.";
            return;
        }

        var request = new UserSkillAssessmentRequest(
            Guid.NewGuid(), skillName, category, requestType, targetLevel, currentLevel,
            DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
        IndependentRequests.Insert(0, new(
            request.Id,
            skillName,
            requestType,
            "Đang làm bài",
            $"Bài kiểm tra cấp độ {targetLevel} đã được chọn ngẫu nhiên.",
            request.SubmittedAt,
            targetLevel));
        ExamStatus = $"Đã giao bài kiểm tra cho kỹ năng {skillName}.";
        OnPropertyChanged(nameof(HasIndependentRequests));
        OnPropertyChanged(nameof(HasNoIndependentRequests));
        AssessmentRequested?.Invoke(request);
    }

    private void OnAssessmentSubmissionsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.NewItems is null)
            return;
        foreach (UserSkillAssessmentSubmission submission in args.NewItems)
            ObserveAssessmentSubmission(submission);
    }

    private void ObserveAssessmentSubmission(UserSkillAssessmentSubmission submission)
    {
        submission.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(UserSkillAssessmentSubmission.IsGraded))
                ApplyAssessmentResult(submission);
        };
        UpdateRequestStatus(submission, submission.IsGraded
            ? submission.IsPassed ? "Đạt" : "Chưa đạt"
            : "Chờ Admin chấm");
        if (submission.IsGraded)
            ApplyAssessmentResult(submission);
    }

    private void ApplyAssessmentResult(UserSkillAssessmentSubmission submission)
    {
        if (!submission.IsGraded || _processedSubmissions.Contains(submission.Id))
            return;

        var requestIndex = IndependentRequests.ToList()
            .FindIndex(request => request.RequestId == submission.RequestId);
        if (requestIndex < 0)
            return;
        _processedSubmissions.Add(submission.Id);

        var passed = submission.IsPassed;
        IndependentRequests[requestIndex] = IndependentRequests[requestIndex] with
        {
            Status = passed ? "Đạt" : "Chưa đạt",
            Detail = passed
                ? $"Đạt {submission.Score:0.##}/10 · {submission.Feedback}"
                : $"Chưa đạt · {submission.Feedback}"
        };

        var existingSkill = Skills.FirstOrDefault(skill =>
            string.Equals(skill.Name, submission.SkillName, StringComparison.OrdinalIgnoreCase));
        if (existingSkill is not null)
        {
            var index = Skills.IndexOf(existingSkill);
            var confirmedLevel = passed
                ? submission.TargetLevel
                : existingSkill.Level;
            Skills[index] = existingSkill with
            {
                Level = confirmedLevel,
                IsLevelHidden = false
            };
            OnPropertyChanged(nameof(SelectedSkillLevel));
        }
        else if (passed)
        {
            Skills.Add(new(
                submission.SkillName,
                submission.Category,
                submission.TargetLevel));
            OnPropertyChanged(nameof(SelectedSkillLevel));
        }

        RefreshKnowledgeTree();
        ExamStatus = passed
            ? $"{submission.SkillName} đã được xác nhận ở cấp {submission.TargetLevel}."
            : $"Đã có kết quả đánh giá {submission.SkillName}; cấp độ đã xác nhận được giữ nguyên.";
    }

    private void UpdateRequestStatus(UserSkillAssessmentSubmission submission, string status)
    {
        var index = IndependentRequests.ToList()
            .FindIndex(request => request.RequestId == submission.RequestId);
        if (index < 0)
            return;

        var request = IndependentRequests[index];
        IndependentRequests[index] = request with
        {
            Status = status,
            Detail = status == "Chờ Admin chấm"
                ? $"Đã nộp bài “{submission.PaperTitle}”."
                : request.Detail
        };
    }

    private void RefreshKnowledgeTree()
    {
        KnowledgeTree.Clear();
        foreach (var node in BuildKnowledgeTree(Skills))
            KnowledgeTree.Add(node);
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

public sealed record UserIndependentSkillRequest(
    Guid RequestId,
    string SkillName,
    string RequestType,
    string Status,
    string Detail,
    string SubmittedAt,
    int TargetLevel);

public sealed class UserAssessmentsViewModel : ViewModelBase
{
    private UserSkillAssessmentRequest? _activeRequest;
    private UserSkillAssessmentPaper? _activePaper;
    private UserSkillAssessmentSubmission? _activeSubmission;
    private bool _isExamOpen;
    private string _statusMessage = "Chọn yêu cầu kiểm tra từ danh mục Kỹ năng để bắt đầu.";

    private static readonly UserSkillAssessmentPaper[] AssessmentBank =
    [
        CreatePaper("*", 1, "Kiểm tra nền tảng · Bài A",
            ("Khi học kỹ năng mới, cách phù hợp nhất là gì?", ["Đọc tài liệu và thực hành", "Bỏ qua ví dụ", "Chỉ ghi nhớ tên"], 0),
            ("Khi gặp lỗi, bước đầu tiên nên làm là gì?", ["Đọc thông báo lỗi", "Xóa toàn bộ dự án", "Đổi máy tính"], 0)),
        CreatePaper("*", 1, "Kiểm tra nền tảng · Bài B",
            ("Tài liệu kỹ thuật thường giúp ích điều gì?", ["Hiểu cách dùng công cụ", "Tăng tốc mạng", "Thay thế mọi kiểm thử"], 0),
            ("Làm thế nào để kiểm chứng kết quả thực hành?", ["Chạy thử và đối chiếu yêu cầu", "Đoán theo cảm giác", "Không cần kiểm tra"], 0)),
        CreatePaper("*", 2, "Kiểm tra cơ bản · Bài A",
            ("Một hàm nên có trách nhiệm như thế nào?", ["Tập trung vào một nhiệm vụ", "Làm mọi việc trong ứng dụng", "Không có đầu ra"], 0),
            ("Kiểm thử đơn vị thường tập trung vào đâu?", ["Một phần nhỏ có thể kiểm tra độc lập", "Toàn bộ mạng Internet", "Thiết kế logo"], 0)),
        CreatePaper("*", 2, "Kiểm tra cơ bản · Bài B",
            ("Kiểm soát phiên bản giúp ích điều gì?", ["Theo dõi lịch sử thay đổi", "Tự động sửa mọi lỗi", "Thay thế cơ sở dữ liệu"], 0),
            ("Khi sửa lỗi, nên làm gì sau khi thay đổi?", ["Chạy lại kiểm thử liên quan", "Xóa lịch sử", "Bỏ qua kết quả"], 0)),
        CreatePaper("*", 3, "Kiểm tra trung cấp · Bài A",
            ("Nguyên tắc tách trách nhiệm nhằm mục đích gì?", ["Giảm phụ thuộc và tăng khả năng bảo trì", "Gộp mọi lớp vào một tệp", "Bỏ kiểm thử"], 0),
            ("Khi API trả lỗi 400, thường cần kiểm tra gì?", ["Dữ liệu đầu vào", "Tốc độ GPU", "Tên nhánh Git"], 0)),
        CreatePaper("*", 3, "Kiểm tra trung cấp · Bài B",
            ("Một giao diện công khai ổn định nên hạn chế điều gì?", ["Thay đổi phá vỡ tương thích", "Tài liệu", "Kiểm thử"], 0),
            ("Dữ liệu nhạy cảm nên được xử lý thế nào?", ["Chỉ thu thập và chia sẻ theo quyền cần thiết", "Ghi vào log công khai", "Đưa vào URL"], 0)),
        CreatePaper("*", 4, "Kiểm tra nâng cao · Bài A",
            ("Khi tối ưu truy vấn chậm, nên bắt đầu từ đâu?", ["Đo đạc và xem kế hoạch thực thi", "Thêm chỉ mục cho mọi cột", "Tắt ràng buộc dữ liệu"], 0),
            ("Thiết kế hệ thống chịu lỗi cần ưu tiên gì?", ["Xác định điểm lỗi và chiến lược phục hồi", "Tăng số lượng nút vô hạn", "Tắt giám sát"], 0)),
        CreatePaper("*", 4, "Kiểm tra nâng cao · Bài B",
            ("Khi thay đổi schema lớn, cách triển khai an toàn là gì?", ["Lập kế hoạch tương thích và migration", "Sửa trực tiếp dữ liệu production", "Không sao lưu"], 0),
            ("Khi nhiều dịch vụ phụ thuộc nhau, nên làm gì?", ["Xác định hợp đồng và xử lý timeout", "Giả định mạng luôn ổn định", "Bỏ logging"], 0)),
        CreatePaper("*", 5, "Kiểm tra chuyên gia · Bài A",
            ("Đánh đổi kiến trúc nên được quyết định dựa trên điều gì?", ["Yêu cầu, rủi ro và số liệu vận hành", "Sở thích cá nhân duy nhất", "Công nghệ mới nhất"], 0),
            ("Khi xử lý sự cố production, ưu tiên đầu tiên là gì?", ["Giảm tác động và khôi phục dịch vụ", "Tìm người để quy trách nhiệm", "Xóa log"], 0)),
        CreatePaper("*", 5, "Kiểm tra chuyên gia · Bài B",
            ("Thay đổi hệ thống quan trọng nên được xác nhận bằng gì?", ["Thử nghiệm, quan sát và phương án rollback", "Cam kết miệng", "Chỉ một lần build"], 0),
            ("Đánh giá hiệu năng nên dựa trên gì?", ["Chỉ số đại diện cho tải và người dùng thực tế", "Một lần chạy ngẫu nhiên", "Kích thước mã nguồn"], 0)),
        CreatePaper("C#", 5, "C# · Chuyên gia",
            ("Tại sao nên dùng CancellationToken trong thao tác async có thể hủy?", ["Cho phép truyền tín hiệu hủy qua các lớp", "Tự động tạo transaction", "Thay thế exception"], 0),
            ("Immutable data thường có lợi ích nào?", ["Giảm thay đổi trạng thái ngoài ý muốn", "Đảm bảo không có lỗi logic", "Tự động mã hóa dữ liệu"], 0)),
        CreatePaper(".NET", 5, ".NET · Chuyên gia",
            ("Trong DI, lifetime Scoped thường phù hợp với điều gì?", ["Phạm vi một request/đơn vị công việc", "Toàn bộ thời gian chạy bất kể phạm vi", "Mỗi lần gọi property"], 0),
            ("Khi xử lý exception trong ứng dụng, nên làm gì?", ["Ghi nhận ngữ cảnh và xử lý tại ranh giới phù hợp", "Bắt mọi lỗi rồi bỏ qua", "Trả về dữ liệu thành công giả"], 0)),
        CreatePaper("SQL", 4, "SQL · Nâng cao",
            ("Index có thể gây đánh đổi nào?", ["Tăng chi phí ghi và dung lượng lưu trữ", "Luôn làm mọi truy vấn nhanh hơn", "Loại bỏ khóa ngoại"], 0),
            ("Transaction giúp đảm bảo điều gì?", ["Nhóm thay đổi dữ liệu theo tính chất ACID", "Tăng kích thước bảng", "Tạo backup tự động"], 0))
    ];

    public UserAssessmentsViewModel()
    {
        Submissions = UserSkillAssessmentStore.Submissions;
        SubmitCommand = new RelayCommand(_ => SubmitAssessment(), _ => CanSubmit);
    }

    public ObservableCollection<UserSkillAssessmentSubmission> Submissions { get; }
    public RelayCommand SubmitCommand { get; }
    public UserSkillAssessmentRequest? ActiveRequest
    {
        get => _activeRequest;
        private set
        {
            if (SetProperty(ref _activeRequest, value))
                OnPropertyChanged(nameof(HasActiveRequest));
        }
    }
    public UserSkillAssessmentPaper? ActivePaper
    {
        get => _activePaper;
        private set => SetProperty(ref _activePaper, value);
    }
    public UserSkillAssessmentSubmission? ActiveSubmission
    {
        get => _activeSubmission;
        private set
        {
            if (SetProperty(ref _activeSubmission, value))
                OnPropertyChanged(nameof(HasActiveSubmission));
        }
    }
    public bool IsExamOpen
    {
        get => _isExamOpen;
        private set
        {
            if (SetProperty(ref _isExamOpen, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public bool HasActiveRequest => ActiveRequest is not null;
    public bool HasActiveSubmission => ActiveSubmission is not null;
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    private bool CanSubmit => IsExamOpen && ActivePaper is not null &&
                              ActivePaper.Questions.All(question => question.SelectedOption is not null);

    public void BeginAssessment(UserSkillAssessmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var candidates = AssessmentBank.Where(paper =>
            paper.Level == request.TargetLevel &&
            string.Equals(paper.SkillName, request.SkillName, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (candidates.Length == 0)
        {
            candidates = AssessmentBank.Where(paper =>
                paper.Level == request.TargetLevel && paper.SkillName == "*").ToArray();
        }
        if (candidates.Length == 0)
        {
            ActiveRequest = request;
            ActivePaper = null;
            IsExamOpen = false;
            StatusMessage = $"Chưa có bài kiểm tra phù hợp cho {request.SkillName} · cấp {request.TargetLevel}.";
            return;
        }

        ActiveRequest = request;
        ActivePaper = candidates[Random.Shared.Next(candidates.Length)];
        ActiveSubmission = null;
        IsExamOpen = true;
        StatusMessage = $"Đã chọn ngẫu nhiên bài kiểm tra cho {request.SkillName} · cấp {request.TargetLevel}.";
    }

    private void SubmitAssessment()
    {
        if (!CanSubmit || ActiveRequest is null || ActivePaper is null)
            return;

        var answerSummary = string.Join(
            Environment.NewLine,
            ActivePaper.Questions.Select((question, index) =>
                $"{index + 1}. {question.Prompt}{Environment.NewLine}   Trả lời: {question.SelectedOption}"));
        var submission = new UserSkillAssessmentSubmission(
            Guid.NewGuid(),
            ActiveRequest.Id,
            "Nguyễn Minh Anh",
            ActiveRequest.SkillName,
            ActiveRequest.Category,
            ActiveRequest.RequestType,
            ActiveRequest.TargetLevel,
            ActivePaper.Title,
            DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            answerSummary);
        UserSkillAssessmentStore.Submissions.Insert(0, submission);
        ActiveSubmission = submission;
        IsExamOpen = false;
        StatusMessage = "Đã nộp bài. Kết quả sẽ hiển thị sau khi Admin chấm.";
    }

    private static UserSkillAssessmentPaper CreatePaper(
        string skillName,
        int level,
        string title,
        params (string Prompt, string[] Options, int CorrectIndex)[] questions) =>
        new(
            skillName,
            level,
            title,
            questions.Select(question => new UserSkillAssessmentQuestion(
                question.Prompt,
                question.Options.Select(option => new UserSkillAssessmentOption(option)),
                question.CorrectIndex)).ToArray());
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
