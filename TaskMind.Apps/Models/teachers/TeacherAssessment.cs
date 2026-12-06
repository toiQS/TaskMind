using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed class TeacherAssessment : ViewModelBase
{
    private string _title;
    private string _className;
    private int _durationMinutes;
    private string _dueDate;
    private string _status;
    private bool _isAssigned;

    public TeacherAssessment(
        string id,
        string title,
        string className,
        int durationMinutes,
        string dueDate,
        string status,
        IEnumerable<TeacherAssessmentQuestion> questions,
        IEnumerable<TeacherAssessmentSubmission> submissions,
        bool isAssigned = true)
    {
        Id = id;
        _title = title;
        _className = className;
        _durationMinutes = durationMinutes;
        _dueDate = dueDate;
        _status = status;
        _isAssigned = isAssigned;
        Questions = new(questions);
        Submissions = new(submissions);
        Questions.CollectionChanged += (_, _) => OnPropertyChanged(nameof(QuestionTypeSummary));
        Submissions.CollectionChanged += (_, _) => OnSubmissionStatsChanged();
        foreach (var submission in Submissions)
            submission.PropertyChanged += (_, _) => OnSubmissionStatsChanged();
    }

    public string Id { get; }
    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string ClassName
    {
        get => _className;
        set
        {
            if (SetProperty(ref _className, value))
                OnPropertyChanged(nameof(AssignmentLabel));
        }
    }
    public int DurationMinutes { get => _durationMinutes; set => SetProperty(ref _durationMinutes, value); }
    public string DueDate { get => _dueDate; set => SetProperty(ref _dueDate, value); }
    public string Status { get => _status; set => SetProperty(ref _status, value); }
    public bool IsAssigned
    {
        get => _isAssigned;
        set
        {
            if (SetProperty(ref _isAssigned, value))
            {
                OnPropertyChanged(nameof(IsInBank));
                OnPropertyChanged(nameof(AssignmentLabel));
            }
        }
    }
    public bool IsInBank => !IsAssigned;
    public string AssignmentLabel => IsAssigned ? ClassName : "Chưa giao lớp";
    public string QuestionTypeSummary => Questions.Count == 0
        ? "Chưa có nội dung"
        : string.Join(", ", Questions.Select(question => question.TypeLabel).Distinct());
    public ObservableCollection<TeacherAssessmentQuestion> Questions { get; }
    public ObservableCollection<TeacherAssessmentSubmission> Submissions { get; }
    public int SubmissionCount => Submissions.Count;
    public int PendingCount => Submissions.Count(submission =>
        !submission.IsGraded && submission.Status != "Chưa nộp");

    private void OnSubmissionStatsChanged()
    {
        OnPropertyChanged(nameof(SubmissionCount));
        OnPropertyChanged(nameof(PendingCount));
    }
}

