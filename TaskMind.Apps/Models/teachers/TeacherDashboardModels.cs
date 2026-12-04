using System.ComponentModel;
using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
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
        Students = new ObservableCollection<TeacherClassStudent>(students);
    }

    public TeacherClass(SchoolManagementRecord source)
        : this(
            source.Id,
            source.Name,
            source.Detail,
            source.ScheduleDays,
            source.ScheduleTime,
            source.ScheduleLocation,
            source.IsActive,
            MapStudents(source.Students))
    {
        SchoolRecord = source;
        source.PropertyChanged += OnSchoolRecordChanged;
        source.Students.CollectionChanged += (_, _) => RefreshStudents();
    }

    public string Id { get; }
    public SchoolManagementRecord? SchoolRecord { get; }
    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value) && SchoolRecord is not null)
                SchoolRecord.Name = value;
        }
    }
    public string Detail
    {
        get => _detail;
        set
        {
            if (SetProperty(ref _detail, value) && SchoolRecord is not null)
                SchoolRecord.Detail = value;
        }
    }
    public string ScheduleDays
    {
        get => _scheduleDays;
        set
        {
            if (SetProperty(ref _scheduleDays, value))
            {
                OnPropertyChanged(nameof(ScheduleSummary));
                if (SchoolRecord is not null)
                    SchoolRecord.ScheduleDays = value;
            }
        }
    }

    public string ScheduleTime
    {
        get => _scheduleTime;
        set
        {
            if (SetProperty(ref _scheduleTime, value))
            {
                OnPropertyChanged(nameof(ScheduleSummary));
                if (SchoolRecord is not null)
                    SchoolRecord.ScheduleTime = value;
            }
        }
    }
    public string Location
    {
        get => _location;
        set
        {
            if (SetProperty(ref _location, value) && SchoolRecord is not null)
                SchoolRecord.ScheduleLocation = value;
        }
    }
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (SetProperty(ref _isActive, value))
            {
                OnPropertyChanged(nameof(Status));
                if (SchoolRecord is not null)
                    SchoolRecord.IsActive = value;
            }
        }
    }

    public string Status => IsActive ? "Đang hoạt động" : "Tạm ngưng";
    public ObservableCollection<TeacherClassStudent> Students { get; }
    public int StudentCount => Students.Count;
    public string ScheduleSummary => $"{ScheduleDays} · {ScheduleTime}";

    private void OnSchoolRecordChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (SchoolRecord is null)
            return;

        switch (e.PropertyName)
        {
            case nameof(SchoolManagementRecord.Name):
                SetProperty(ref _name, SchoolRecord.Name, nameof(Name));
                break;
            case nameof(SchoolManagementRecord.Detail):
                SetProperty(ref _detail, SchoolRecord.Detail, nameof(Detail));
                break;
            case nameof(SchoolManagementRecord.ScheduleDays):
                if (SetProperty(ref _scheduleDays, SchoolRecord.ScheduleDays, nameof(ScheduleDays)))
                    OnPropertyChanged(nameof(ScheduleSummary));
                break;
            case nameof(SchoolManagementRecord.ScheduleTime):
                if (SetProperty(ref _scheduleTime, SchoolRecord.ScheduleTime, nameof(ScheduleTime)))
                    OnPropertyChanged(nameof(ScheduleSummary));
                break;
            case nameof(SchoolManagementRecord.ScheduleLocation):
                SetProperty(ref _location, SchoolRecord.ScheduleLocation, nameof(Location));
                break;
            case nameof(SchoolManagementRecord.IsActive):
                if (SetProperty(ref _isActive, SchoolRecord.IsActive, nameof(IsActive)))
                    OnPropertyChanged(nameof(Status));
                break;
        }
    }

    private void RefreshStudents()
    {
        if (SchoolRecord is null)
            return;
        Students.Clear();
        foreach (var student in MapStudents(SchoolRecord.Students))
            Students.Add(student);
        OnPropertyChanged(nameof(StudentCount));
    }

    private static IEnumerable<TeacherClassStudent> MapStudents(IEnumerable<SchoolClassStudent> students) =>
        students.Select(student => new TeacherClassStudent(
            student.Id,
            student.StudentCode,
            student.Name,
            student.Evaluations.Select(evaluation => new TeacherStudentEvaluation(
                evaluation.Title,
                evaluation.Date,
                evaluation.Score,
                evaluation.Status,
                evaluation.Comment)).ToArray()));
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

public static class TeacherAssessmentStore
{
    public static ObservableCollection<TeacherAssessment> AssignedAssessments { get; } = [];
    public static ObservableCollection<TeacherAssessment> BankAssessments { get; } = [];
}

public enum TeacherAssessmentQuestionType
{
    MultipleChoice,
    TrueFalse,
    Essay,
    Code
}

public sealed record TeacherAssessmentQuestion(
    string Prompt,
    IReadOnlyList<string> Options,
    decimal Points,
    TeacherAssessmentQuestionType Type = TeacherAssessmentQuestionType.MultipleChoice,
    string? AnswerKey = null)
{
    public string TypeLabel => Type switch
    {
        TeacherAssessmentQuestionType.MultipleChoice => "Trắc nghiệm",
        TeacherAssessmentQuestionType.TrueFalse => "Đúng / Sai",
        TeacherAssessmentQuestionType.Essay => "Tự luận",
        TeacherAssessmentQuestionType.Code => "Tệp mã nguồn",
        _ => throw new ArgumentOutOfRangeException(nameof(Type), Type, "Loại câu hỏi không được hỗ trợ.")
    };
}

public sealed class TeacherAssessmentSubmission : ViewModelBase
{
    private decimal? _score;
    private string _status;

    public TeacherAssessmentSubmission(
        string studentName,
        string submittedAt,
        decimal? score,
        string status,
        IEnumerable<TeacherSubmissionAnswer> answers,
        string studentCode = "")
    {
        StudentName = studentName;
        StudentCode = studentCode;
        SubmittedAt = submittedAt;
        _score = score;
        _status = status;
        Answers = answers.ToArray();
    }

    public string StudentName { get; }
    public string StudentCode { get; }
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
    private readonly Conversation _source;
    private readonly string _teacherId;
    private readonly string _teacherName;

    public TeacherConversation(Conversation source, string teacherId, string teacherName)
    {
        _source = source;
        _teacherId = teacherId;
        _teacherName = teacherName;
        Members = [];
        Messages = new ConversationMessageViewCollection(teacherId);
        Messages.SetSource(source);
        _source.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Conversation.LastMessage))
                PropertyChanged?.Invoke(this, new(nameof(LastMessage)));
            else if (e.PropertyName == nameof(Conversation.LastMessageTime))
                PropertyChanged?.Invoke(this, new(nameof(LastMessageTime)));
        };
        _source.Members.CollectionChanged += (_, _) => RefreshMembers();
        RefreshMembers();
    }

    public string Name => _source.Name;
    public string Context => _source.Context;
    public string LastMessage => _source.LastMessage;
    public string LastMessageTime => _source.LastMessageTime;
    public int UnreadCount => 0;
    public ObservableCollection<ConversationMember> Members { get; }
    public ConversationMessageViewCollection Messages { get; }

    public void SendMessage(string content, string time) =>
        _source.AddMessage(new ConversationMessage(_teacherId, _teacherName, content, time));

    private void RefreshMembers()
    {
        Members.Clear();
        foreach (var member in _source.Members)
            Members.Add(member);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

