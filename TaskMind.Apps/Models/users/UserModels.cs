using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed record UserExperience(
    string Title,
    string Organization,
    string Role,
    string StartDate,
    string EndDate,
    string Description,
    bool IsEducation);

public sealed record UserSkill(
    string Name,
    string Category,
    int Level,
    string ParentName = "")
{
    public bool IsLevelHidden { get; init; }
    public string LevelLabel => IsLevelHidden
        ? "Đang chờ đánh giá lại"
        : Level switch
        {
            1 => "Mới bắt đầu",
            2 => "Cơ bản",
            3 => "Trung cấp",
            4 => "Nâng cao",
            5 => "Chuyên gia",
            _ => "Chưa xác định"
        };
}

public sealed record UserSkillAssessmentRequest(
    Guid Id,
    string SkillName,
    string Category,
    string RequestType,
    int TargetLevel,
    int? CurrentLevel,
    string SubmittedAt);

public sealed record UserSkillAssessmentOption(string Text);

public sealed class UserSkillAssessmentQuestion : ViewModelBase
{
    private string? _selectedOption;

    public UserSkillAssessmentQuestion(
        string prompt,
        IEnumerable<UserSkillAssessmentOption> options,
        int correctOptionIndex)
    {
        Prompt = prompt;
        Options = new(options);
        CorrectOptionIndex = correctOptionIndex;
    }

    public string Prompt { get; }
    public ObservableCollection<UserSkillAssessmentOption> Options { get; }
    public int CorrectOptionIndex { get; }
    public string? SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (SetProperty(ref _selectedOption, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
}

public sealed record UserSkillAssessmentPaper(
    string SkillName,
    int Level,
    string Title,
    IReadOnlyList<UserSkillAssessmentQuestion> Questions);

public sealed class UserSkillAssessmentSubmission : ViewModelBase
{
    private decimal? _score;
    private string _feedback = string.Empty;

    public UserSkillAssessmentSubmission(
        Guid id,
        Guid requestId,
        string userName,
        string skillName,
        string category,
        string requestType,
        int targetLevel,
        string paperTitle,
        string submittedAt,
        string answerSummary)
    {
        Id = id;
        RequestId = requestId;
        UserName = userName;
        SkillName = skillName;
        Category = category;
        RequestType = requestType;
        TargetLevel = targetLevel;
        PaperTitle = paperTitle;
        SubmittedAt = submittedAt;
        AnswerSummary = answerSummary;
    }

    public Guid Id { get; }
    public Guid RequestId { get; }
    public string UserName { get; }
    public string SkillName { get; }
    public string Category { get; }
    public string RequestType { get; }
    public int TargetLevel { get; }
    public string PaperTitle { get; }
    public string SubmittedAt { get; }
    public string AnswerSummary { get; }
    public decimal? Score
    {
        get => _score;
        private set
        {
            if (SetProperty(ref _score, value))
            {
                OnPropertyChanged(nameof(IsGraded));
                OnPropertyChanged(nameof(Status));
            }
        }
    }
    public string Feedback
    {
        get => _feedback;
        private set
        {
            if (SetProperty(ref _feedback, value))
                OnPropertyChanged(nameof(FeedbackLabel));
        }
    }
    public string FeedbackLabel => Feedback;
    public bool IsGraded => Score.HasValue;
    public bool IsPassed => Score >= 5m;
    public string Status => !IsGraded ? "Chờ Admin chấm" : IsPassed ? "Đạt" : "Chưa đạt";

    public void Grade(decimal score, string feedback)
    {
        if (IsGraded)
            throw new InvalidOperationException("Bài kiểm tra này đã được chấm.");
        if (score is < 0 or > 10)
            throw new ArgumentOutOfRangeException(nameof(score), "Điểm phải nằm trong khoảng 0 đến 10.");
        if (string.IsNullOrWhiteSpace(feedback))
            throw new ArgumentException("Vui lòng nhập nhận xét chấm bài.", nameof(feedback));

        Feedback = feedback.Trim();
        Score = score;
    }
}

public static class UserSkillAssessmentStore
{
    public static ObservableCollection<UserSkillAssessmentSubmission> Submissions { get; } = [];
}

public sealed record UserJob(
    string Title,
    string Company,
    string Location,
    string JobType,
    string Industry,
    string ExperienceLevel,
    string Description,
    string Requirements,
    string Contact,
    string Deadline,
    bool IsEligible = true);

public sealed record UserColleague(
    string Name,
    string Role,
    string Company,
    string Position);

public sealed class UserSkillTreeNode
{
    public UserSkillTreeNode(string name, string levelLabel = "")
    {
        Name = name;
        LevelLabel = levelLabel;
    }

    public string Name { get; }
    public string LevelLabel { get; }
    public ObservableCollection<UserSkillTreeNode> Children { get; } = [];
}

public sealed record UserReview(
    string PersonName,
    string Role,
    string Company,
    string Position,
    string Comment,
    int Score,
    bool IsSent);

public sealed record UserConversationMember(string Name, string Role);

public sealed class UserConversationMessage
{
    public UserConversationMessage(string sender, string content, DateTime sentAt)
    {
        Sender = sender;
        Content = content;
        SentAt = sentAt;
    }

    public string Sender { get; }
    public string Content { get; }
    public DateTime SentAt { get; }
    public string TimeLabel => SentAt.ToString("HH:mm");
}

public sealed class UserConversation
{
    public UserConversation(
        string title,
        string context,
        IEnumerable<UserConversationMember> members,
        IEnumerable<UserConversationMessage> messages)
    {
        Title = title;
        Context = context;
        Members = new(members);
        Messages = new(messages);
    }

    public string Title { get; }
    public string Context { get; }
    public ObservableCollection<UserConversationMember> Members { get; }
    public ObservableCollection<UserConversationMessage> Messages { get; }
}
