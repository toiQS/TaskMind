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
    private readonly Dictionary<string, Guid> _skillIds = new(StringComparer.OrdinalIgnoreCase);
    private string _dataNotice = "Đang tải kỹ năng từ API...";

    public UserSkillsViewModel()
    {
        Skills = [];
        KnowledgeTree = BuildKnowledgeTree(Skills);
        SkillLevels = ["Mới bắt đầu", "Cơ bản", "Trung cấp", "Nâng cao", "Chuyên gia"];
        _selectedTargetLevel = SkillLevels[4];
        SkillCategories = ["Lập trình", "Giao diện", "Dữ liệu", "Kiến trúc", "Kỹ năng mềm", "Khác"];
        _newSkillCategory = SkillCategories[0];
        _newSkillTargetLevel = SkillLevels[0];
        RequestExamCommand = new RelayCommand(_ => RequestLevelUpAssessment());
        RequestNewSkillCommand = new RelayCommand(_ => RequestNewSkillAssessment());
        RequestReassessmentCommand = new RelayCommand(_ => RequestSkillReassessment());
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
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    public sealed record SkillPage(IReadOnlyList<SkillResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record SkillResponse(Guid Id, string Name, string Level, string Category);
    public sealed record SkillRequestPage(
        IReadOnlyList<SkillRequestResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record SkillRequestResponse(
        Guid Id, Guid SkillId, string SkillName, string RequestedLevel, string Status, string? DecisionNote);

    private async Task LoadAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<SkillPage>("me/skills?page=1&pageSize=50");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Skills.Clear();
            _skillIds.Clear();
            foreach (var item in response.Data.Items)
            {
                Skills.Add(new UserSkill(item.Name, item.Category, ParseLevel(item.Level)));
                _skillIds[item.Name] = item.Id;
            }
            RefreshKnowledgeTree();
            _selectedSkillName = Skills.FirstOrDefault()?.Name ?? string.Empty;
            OnPropertyChanged(nameof(SelectedSkillName));
            DataNotice = "Kỹ năng được tải từ API.";

            var requests = await ApiServices.Shared.GetAsync<SkillRequestPage>("me/skill-level-requests");
            if (requests.Succeeded && requests.Data is not null)
            {
                IndependentRequests.Clear();
                foreach (var request in requests.Data.Items)
                {
                    IndependentRequests.Add(new(
                        request.Id,
                        request.SkillName,
                        "Yêu cầu đánh giá",
                        request.Status,
                        request.DecisionNote ?? $"Cấp hiện tại: {request.RequestedLevel}",
                        "",
                        ParseLevel(request.RequestedLevel)));
                }
                OnPropertyChanged(nameof(HasIndependentRequests));
                OnPropertyChanged(nameof(HasNoIndependentRequests));
            }
            else
            {
                DataNotice = $"Kỹ năng tải thành công; không tải được yêu cầu đánh giá: {requests.Message}";
            }
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải kỹ năng đã hết thời gian chờ.";
        }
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
    private string _examStatus = "Chọn kỹ năng để gửi yêu cầu đánh giá qua API.";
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
        _ = RequestSkillLevelAsync(skill, "Nâng cấp kỹ năng", targetLevel);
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
                request.Status is ("Đang làm bài" or "Chờ Admin chấm" or "Đang xử lý" or "Pending") &&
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
        _ = ProposeSkillAsync(name, NewSkillCategory, targetLevel);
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
                request.Status is ("Đang làm bài" or "Chờ Admin chấm" or "Đang xử lý" or "Pending") &&
                string.Equals(request.SkillName, skill.Name, StringComparison.OrdinalIgnoreCase)))
        {
            ExamStatus = "Kỹ năng này đã có một bài kiểm tra đang xử lý.";
            return;
        }

        _ = RequestSkillLevelAsync(skill, "Đánh giá lại", skill.Level);
    }

    private async Task RequestSkillLevelAsync(UserSkill skill, string requestType, int targetLevel)
    {
        if (!_skillIds.TryGetValue(skill.Name, out var skillId))
        {
            ExamStatus = "Không tìm thấy mã kỹ năng từ API.";
            return;
        }

        try
        {
            var response = await ApiServices.Shared.PostAsync<OperationResponse>(
                $"me/skills/{skillId:D}/assessment-requests",
                new
                {
                    skillId,
                    description = $"{requestType}; cấp mục tiêu {targetLevel}",
                    assessmentSubmissionId = (Guid?)null
                });
            if (!response.Succeeded || response.Data is null)
            {
                ExamStatus = response.Message;
                return;
            }

            if (response.Data.Id is { } requestId)
            {
                AddRequest(requestId, skill.Name, requestType, response.Message, targetLevel);
                AssessmentRequested?.Invoke(new UserSkillAssessmentRequest(
                    requestId,
                    skill.Name,
                    skill.Category,
                    requestType,
                    targetLevel,
                    skill.Level,
                    DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
            }
            ExamStatus = response.Message;
            DataNotice = "API ghi nhận yêu cầu đánh giá. API hiện chưa cung cấp bài kiểm tra/câu hỏi cho yêu cầu này.";
        }
        catch (HttpRequestException exception)
        {
            ExamStatus = exception.Message;
        }
        catch (TaskCanceledException)
        {
            ExamStatus = "Yêu cầu đánh giá kỹ năng đã hết thời gian chờ.";
        }
    }

    private async Task ProposeSkillAsync(string name, string category, int targetLevel)
    {
        try
        {
            var response = await ApiServices.Shared.PostAsync<OperationResponse>(
                "skill-proposals",
                new { name, category });
            if (!response.Succeeded || response.Data is null)
            {
                ExamStatus = response.Message;
                return;
            }

            if (response.Data.Id is { } requestId)
                AddRequest(requestId, name, "Đề xuất kỹ năng", response.Message, targetLevel);
            NewSkillName = string.Empty;
            ExamStatus = response.Message;
            DataNotice = "API đã nhận đề xuất kỹ năng; API không lưu cấp độ mục tiêu của đề xuất.";
        }
        catch (HttpRequestException exception)
        {
            ExamStatus = exception.Message;
        }
        catch (TaskCanceledException)
        {
            ExamStatus = "Yêu cầu đề xuất kỹ năng đã hết thời gian chờ.";
        }
    }

    private void AddRequest(Guid requestId, string skillName, string requestType, string detail, int targetLevel)
    {
        IndependentRequests.Insert(0, new(
            requestId,
            skillName,
            requestType,
            "Đang xử lý",
            detail,
            DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            targetLevel));
        OnPropertyChanged(nameof(HasIndependentRequests));
        OnPropertyChanged(nameof(HasNoIndependentRequests));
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

    public sealed record OperationResponse(Guid? Id, string Status, string Message);
}

