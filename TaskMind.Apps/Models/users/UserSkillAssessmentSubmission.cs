using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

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

