using System.Net.Http;
using System.Collections.ObjectModel;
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
    private readonly UserApiService _api = UserApiService.Shared;
    private readonly Dictionary<string, Guid> _skillIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, UserApiService.SkillCatalogItemResponse> _catalog =
        new(StringComparer.OrdinalIgnoreCase);

    public UserSkillsViewModel()
    {
        Skills = [];
        KnowledgeTree = BuildKnowledgeTree(Skills);
        SkillLevels = ["Mới bắt đầu", "Cơ bản", "Trung cấp", "Nâng cao", "Chuyên gia"];
        _selectedTargetLevel = SkillLevels[4];
        SkillCategories = ["Lập trình", "Giao diện", "Dữ liệu", "Kiến trúc", "Kỹ năng mềm", "Khác"];
        _newSkillCategory = SkillCategories[0];
        _newSkillTargetLevel = SkillLevels[0];
        RequestExamCommand = new AsyncRelayCommand(RequestLevelUpAsync);
        RequestNewSkillCommand = new AsyncRelayCommand(AddNewSkillAsync);
        RequestReassessmentCommand = new AsyncRelayCommand(RequestSkillReassessmentAsync);
        _ = LoadDataAsync();
    }

    public ObservableCollection<UserSkill> Skills { get; }
    public ObservableCollection<UserSkillTreeNode> KnowledgeTree { get; }
    public ObservableCollection<string> SkillCategories { get; }
    public ObservableCollection<string> SkillLevels { get; }
    public ObservableCollection<UserIndependentSkillRequest> IndependentRequests { get; } = [];
    public AsyncRelayCommand RequestExamCommand { get; }
    public AsyncRelayCommand RequestNewSkillCommand { get; }
    public AsyncRelayCommand RequestReassessmentCommand { get; }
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

    private async Task RequestLevelUpAsync()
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
        if (targetLevel != skill.Level + 1)
        {
            ExamStatus = "API chỉ hỗ trợ yêu cầu nâng từng một cấp độ mỗi lần.";
            return;
        }
        if (!_skillIds.TryGetValue(skill.Name, out var skillId))
        {
            ExamStatus = "Không tìm thấy mã kỹ năng từ API. Tải lại danh sách trước khi thử lại.";
            return;
        }

        try
        {
            var requestId = await _api.CreateSkillLevelUpRequestAsync(skillId);
            await LoadRequestsAsync();
            ExamStatus = $"Đã gửi yêu cầu đánh giá kỹ năng {skill.Name} (mã {requestId}).";
        }
        catch (TaskMindApiException exception)
        {
            ExamStatus = $"Không thể gửi yêu cầu nâng cấp: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            ExamStatus = $"Không thể kết nối để gửi yêu cầu nâng cấp: {exception.Message}";
        }
    }

    private async Task AddNewSkillAsync()
    {
        var name = NewSkillName.Trim();
        if (name.Length == 0)
        {
            ExamStatus = "Nhập tên kỹ năng muốn bổ sung.";
            return;
        }
        if (_skillIds.ContainsKey(name))
        {
            ExamStatus = "Kỹ năng đã có trong hồ sơ.";
            return;
        }
        if (!_catalog.TryGetValue(name, out var skill))
        {
            ExamStatus = "Chỉ có thể thêm kỹ năng đã được duyệt trong danh mục. Hãy nhập đúng tên kỹ năng.";
            return;
        }
        var targetLevel = SkillLevels.IndexOf(NewSkillTargetLevel) + 1;
        if (targetLevel < 1)
        {
            ExamStatus = "Vui lòng chọn cấp độ kỹ năng cần đánh giá.";
            return;
        }
        try
        {
            var added = await _api.AddMySkillAsync(skill.Id, ToApiLevel(targetLevel));
            await LoadSkillsAsync();
            NewSkillName = string.Empty;
            ExamStatus = $"Đã thêm {added.Name} vào hồ sơ ở cấp {targetLevel}; đây là kỹ năng tự khai báo, chưa được đánh giá.";
        }
        catch (TaskMindApiException exception)
        {
            ExamStatus = $"Không thể thêm kỹ năng: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            ExamStatus = $"Không thể kết nối để thêm kỹ năng: {exception.Message}";
        }
    }

    private Task RequestSkillReassessmentAsync()
    {
        var skill = Skills.FirstOrDefault(item =>
            string.Equals(item.Name, SelectedSkillName, StringComparison.Ordinal));
        if (skill is null)
        {
            ExamStatus = "Vui lòng chọn kỹ năng hợp lệ trong hồ sơ.";
            return Task.CompletedTask;
        }
        ExamStatus = "API hiện không hỗ trợ yêu cầu đánh giá lại cùng cấp độ.";
        return Task.CompletedTask;
    }

    private async Task LoadDataAsync()
    {
        ExamStatus = "Đang tải kỹ năng và yêu cầu từ TaskMind...";
        try
        {
            var catalog = await _api.GetSkillCatalogAsync();
            _catalog.Clear();
            foreach (var item in catalog)
                _catalog[item.Name] = item;
            await LoadSkillsAsync();
            await LoadRequestsAsync();
            ExamStatus = string.Empty;
        }
        catch (TaskMindApiException exception)
        {
            ExamStatus = $"Không thể tải dữ liệu kỹ năng: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            ExamStatus = $"Không thể kết nối để tải kỹ năng: {exception.Message}";
        }
    }

    private async Task LoadSkillsAsync()
    {
        var skills = await _api.GetMySkillsAsync();
        Skills.Clear();
        _skillIds.Clear();
        foreach (var item in skills)
        {
            var level = ParseLevel(item.Level);
            Skills.Add(new(item.Name, item.Category, level));
            _skillIds[item.Name] = item.SkillId;
        }
        if (Skills.Count > 0 && !Skills.Any(skill => skill.Name == SelectedSkillName))
            SelectedSkillName = Skills[0].Name;
        RefreshKnowledgeTree();
        OnPropertyChanged(nameof(SelectedSkillLevel));
    }

    private async Task LoadRequestsAsync()
    {
        var requests = await _api.GetMySkillLevelUpRequestsAsync();
        IndependentRequests.Clear();
        foreach (var request in requests)
        {
            var currentLevel = ParseLevel(request.CurrentLevel);
            IndependentRequests.Add(new(
                request.Id,
                request.SkillName,
                request.RequestType,
                request.Status,
                request.RejectionReason ?? (request.SubmissionId.HasValue
                    ? $"Bài nộp: {request.SubmissionId}"
                    : "Đang chờ quy trình đánh giá trên TaskMind."),
                string.Empty,
                Math.Min(currentLevel + 1, 5)));
        }
        OnPropertyChanged(nameof(HasIndependentRequests));
        OnPropertyChanged(nameof(HasNoIndependentRequests));
    }

    private static int ParseLevel(string level) => level.Trim().ToLowerInvariant() switch
    {
        "beginner" => 1,
        "basic" => 2,
        "intermediate" => 3,
        "advanced" => 4,
        "expert" => 5,
        _ => int.TryParse(level, out var value) ? Math.Clamp(value, 1, 5) : 1
    };

    private static string ToApiLevel(int level) => level switch
    {
        1 => "Beginner",
        2 => "Basic",
        3 => "Intermediate",
        4 => "Advanced",
        5 => "Expert",
        _ => throw new ArgumentOutOfRangeException(nameof(level))
    };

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

