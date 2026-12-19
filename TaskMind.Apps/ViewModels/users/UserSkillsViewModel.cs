using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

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
        _ = LoadAsync();
    }

    public ObservableCollection<UserSkill> Skills { get; }
    public ObservableCollection<UserSkillTreeNode> KnowledgeTree { get; }
    public ObservableCollection<string> SkillCategories { get; }
    public ObservableCollection<string> SkillLevels { get; }
    public ObservableCollection<UserIndependentSkillRequest> IndependentRequests { get; } = [];
    public RelayCommand RequestExamCommand { get; }
    public RelayCommand RequestNewSkillCommand { get; }
    public RelayCommand RequestReassessmentCommand { get; }

    public sealed record SkillPage(IReadOnlyList<SkillResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record SkillResponse(Guid Id, string Name, string Level, string Category);

    private async Task LoadAsync()
    {
        var response = await ApiServices.Shared.GetAsync<SkillPage>("me/skills?page=1&pageSize=50");
        if (!response.Succeeded || response.Data is null)
            return;

        var skills = response.Data.Items.Select(skill => new UserSkill(skill.Name, skill.Category, ParseLevel(skill.Level))).ToList();
        if (skills.Count == 0)
            return;

        Skills.Clear();
        foreach (var skill in skills)
            Skills.Add(skill);
        RefreshKnowledgeTree();
        _selectedSkillName = Skills[0].Name;
        OnPropertyChanged(nameof(SelectedSkillName));
    }

    private static int ParseLevel(string level) => level switch
    {
        "Beginner" or "Mới bắt đầu" => 1,
        "Basic" or "Cơ bản" => 2,
        "Intermediate" or "Trung cấp" => 3,
        "Advanced" or "Nâng cao" => 4,
        "Expert" or "Chuyên gia" => 5,
        _ => 1
    };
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

