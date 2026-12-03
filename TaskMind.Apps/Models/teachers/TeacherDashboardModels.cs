using System.ComponentModel;
using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed record TeacherSectionMenuItem(string Key, string Title, string Symbol);

public sealed record TeacherMetric(string Title, string Value, string Caption, string Symbol);

public sealed record TeacherActivity(string Title, string Detail, string Status, string Time);

public sealed class TeacherClass : ViewModelBase
{
    private string _name;
    private string _detail;
    private string _scheduleDays;
    private string _scheduleTime;
    private string _location;
    private bool _isActive;

    public TeacherClass(
        string id,
        string name,
        string detail,
        string scheduleDays,
        string scheduleTime,
        string location,
        bool isActive,
        IEnumerable<TeacherClassStudent> students)
    {
        Id = id;
        _name = name;
        _detail = detail;
        _scheduleDays = scheduleDays;
        _scheduleTime = scheduleTime;
        _location = location;
        _isActive = isActive;
        Students = students.ToArray();
    }

    public string Id { get; }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Detail { get => _detail; set => SetProperty(ref _detail, value); }
    public string ScheduleDays
    {
        get => _scheduleDays;
        set
        {
            if (SetProperty(ref _scheduleDays, value))
                OnPropertyChanged(nameof(ScheduleSummary));
        }
    }

    public string ScheduleTime
    {
        get => _scheduleTime;
        set
        {
            if (SetProperty(ref _scheduleTime, value))
                OnPropertyChanged(nameof(ScheduleSummary));
        }
    }
    public string Location { get => _location; set => SetProperty(ref _location, value); }
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (SetProperty(ref _isActive, value))
                OnPropertyChanged(nameof(Status));
        }
    }

    public string Status => IsActive ? "Đang hoạt động" : "Tạm ngưng";
    public IReadOnlyList<TeacherClassStudent> Students { get; }
    public int StudentCount => Students.Count;
    public string ScheduleSummary => $"{ScheduleDays} · {ScheduleTime}";
}

public sealed record TeacherClassStudent(
    string Id,
    string StudentCode,
    string Name,
    IReadOnlyList<TeacherStudentEvaluation> Evaluations);

public sealed record TeacherStudentEvaluation(
    string Title,
    string Date,
    string Score,
    string Status,
    string Comment);

public sealed class TeacherAssessment : ViewModelBase
{
    private string _title;
    private string _className;
    private int _durationMinutes;
    private string _dueDate;
    private string _status;

    public TeacherAssessment(
        string id,
        string title,
        string className,
        int durationMinutes,
        string dueDate,
        string status,
        IEnumerable<TeacherAssessmentQuestion> questions,
        IEnumerable<TeacherAssessmentSubmission> submissions)
    {
        Id = id;
        _title = title;
        _className = className;
        _durationMinutes = durationMinutes;
        _dueDate = dueDate;
        _status = status;
        Questions = new(questions);
        Submissions = new(submissions);
        Submissions.CollectionChanged += (_, _) => OnSubmissionStatsChanged();
        foreach (var submission in Submissions)
            submission.PropertyChanged += (_, _) => OnSubmissionStatsChanged();
    }

    public string Id { get; }
    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string ClassName { get => _className; set => SetProperty(ref _className, value); }
    public int DurationMinutes { get => _durationMinutes; set => SetProperty(ref _durationMinutes, value); }
    public string DueDate { get => _dueDate; set => SetProperty(ref _dueDate, value); }
    public string Status { get => _status; set => SetProperty(ref _status, value); }
    public ObservableCollection<TeacherAssessmentQuestion> Questions { get; }
    public ObservableCollection<TeacherAssessmentSubmission> Submissions { get; }
    public int SubmissionCount => Submissions.Count;
    public int PendingCount => Submissions.Count(submission => !submission.IsGraded);

    private void OnSubmissionStatsChanged()
    {
        OnPropertyChanged(nameof(SubmissionCount));
        OnPropertyChanged(nameof(PendingCount));
    }
}

public sealed record TeacherAssessmentQuestion(
    string Prompt,
    IReadOnlyList<string> Options,
    decimal Points);

public sealed class TeacherAssessmentSubmission : ViewModelBase
{
    private decimal? _score;
    private string _status;

    public TeacherAssessmentSubmission(
        string studentName,
        string submittedAt,
        decimal? score,
        string status,
        IEnumerable<TeacherSubmissionAnswer> answers)
    {
        StudentName = studentName;
        SubmittedAt = submittedAt;
        _score = score;
        _status = status;
        Answers = answers.ToArray();
    }

    public string StudentName { get; }
    public string SubmittedAt { get; }
    public decimal? Score
    {
        get => _score;
        set
        {
            if (SetProperty(ref _score, value))
            {
                OnPropertyChanged(nameof(ScoreLabel));
                OnPropertyChanged(nameof(IsGraded));
            }
        }
    }

    public string ScoreLabel => Score?.ToString("0.##") ?? "Chưa có điểm";
    public string Status
    {
        get => _status;
        set
        {
            SetProperty(ref _status, value);
        }
    }
    public bool IsGraded => Score.HasValue;
    public IReadOnlyList<TeacherSubmissionAnswer> Answers { get; }
}

public sealed record TeacherSubmissionAnswer(string Question, string Answer);

public sealed class TeacherSkillReview : ViewModelBase
{
    private string _status;

    public TeacherSkillReview(
        string studentName,
        string skill,
        string currentLevel,
        string requestedLevel,
        string context,
        string requestedAt,
        string status)
    {
        StudentName = studentName;
        Skill = skill;
        CurrentLevel = currentLevel;
        RequestedLevel = requestedLevel;
        Context = context;
        RequestedAt = requestedAt;
        _status = status;
    }

    public string StudentName { get; }
    public string Skill { get; }
    public string CurrentLevel { get; }
    public string RequestedLevel { get; }
    public string Context { get; }
    public string RequestedAt { get; }
    public string Status { get => _status; set => SetProperty(ref _status, value); }
    public bool IsPending => Status == "Đang chờ";
}

public sealed record TeacherScheduleEntry(
    string Id,
    string Title,
    string Type,
    DateTime Date,
    string Time,
    string Location,
    string RelatedClass)
{
    public bool CanRemove => !Id.StartsWith("SCHOOL-", StringComparison.Ordinal);
}

public sealed class TeacherCalendarDay(DateTime date) : ViewModelBase
{
    private bool _isSelected;

    public DateTime Date { get; } = date;
    public string DayName => Date.ToString("ddd").ToUpperInvariant();
    public string DayNumber => Date.ToString("dd");
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public sealed class TeacherConversation : INotifyPropertyChanged
{
    private string _lastMessage;
    private string _lastMessageTime;

    public TeacherConversation(
        string name,
        string context,
        string lastMessage,
        string lastMessageTime,
        int unreadCount,
        IEnumerable<TeacherConversationMember> members,
        IEnumerable<TeacherConversationMessage> messages)
    {
        Name = name;
        Context = context;
        _lastMessage = lastMessage;
        _lastMessageTime = lastMessageTime;
        UnreadCount = unreadCount;
        Members = new(members);
        Messages = new(messages);
    }

    public string Name { get; }
    public string Context { get; }
    public string LastMessage
    {
        get => _lastMessage;
        set
        {
            if (_lastMessage == value)
                return;
            _lastMessage = value;
            PropertyChanged?.Invoke(this, new(nameof(LastMessage)));
        }
    }

    public string LastMessageTime
    {
        get => _lastMessageTime;
        set
        {
            if (_lastMessageTime == value)
                return;
            _lastMessageTime = value;
            PropertyChanged?.Invoke(this, new(nameof(LastMessageTime)));
        }
    }

    public int UnreadCount { get; }
    public ObservableCollection<TeacherConversationMember> Members { get; }
    public ObservableCollection<TeacherConversationMessage> Messages { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed record TeacherConversationMember(string Name, string Role, string Detail);

public sealed record TeacherConversationMessage(
    string Sender,
    string Content,
    string Time,
    bool IsOutgoing);
