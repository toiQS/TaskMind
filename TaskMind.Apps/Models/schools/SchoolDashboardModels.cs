using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolMenuItem(string Key, string Title, string Symbol);

public sealed record SchoolMetric(string Title, string Value, string Caption, string Symbol);

public sealed record SchoolActivity(string Title, string Detail, string Status, string Time);

public sealed class SchoolManagementRecord : TaskMind.Apps.Utilities.ViewModelBase
{
    private string _name;
    private string _detail;
    private string _scheduleDays;
    private string _scheduleTime;
    private string _scheduleLocation;
    private bool _isActive;

    public SchoolManagementRecord(
        string id,
        string name,
        string detail,
        bool isActive = true,
        IEnumerable<string>? teachers = null,
        string scheduleDays = "",
        string scheduleTime = "",
        string scheduleLocation = "",
        IEnumerable<SchoolClassStudent>? students = null,
        IEnumerable<SchoolSubjectTeacher>? subjectTeachers = null)
    {
        Id = id;
        _name = name;
        _detail = detail;
        _isActive = isActive;
        Teachers = new ObservableCollection<string>(teachers ?? Array.Empty<string>());
        _scheduleDays = scheduleDays;
        _scheduleTime = scheduleTime;
        _scheduleLocation = scheduleLocation;
        Students = (students ?? Array.Empty<SchoolClassStudent>()).ToArray();
        SubjectTeachers = new ObservableCollection<SchoolSubjectTeacher>(
            subjectTeachers ?? Array.Empty<SchoolSubjectTeacher>());
        Teachers.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoTeachers));
        SubjectTeachers.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoTeachers));
    }

    public string Id { get; }
    public ObservableCollection<string> Teachers { get; }
    public bool HasNoTeachers => Teachers.Count == 0 && SubjectTeachers.Count == 0;
    public IReadOnlyList<SchoolClassStudent> Students { get; }
    public ObservableCollection<SchoolSubjectTeacher> SubjectTeachers { get; }
    public int StudentCount => Students.Count;
    public string StudentCountLabel => $"{StudentCount} học viên minh họa";
    public bool HasStudents => StudentCount > 0;
    public bool HasNoStudents => StudentCount == 0;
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

    public string ScheduleLocation
    {
        get => _scheduleLocation;
        set
        {
            if (SetProperty(ref _scheduleLocation, value))
                OnPropertyChanged(nameof(ScheduleSummary));
        }
    }

    public string ScheduleSummary => string.Join(
        " · ",
        new[] { ScheduleDays, ScheduleTime }.Where(value => !string.IsNullOrWhiteSpace(value)));

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Detail
    {
        get => _detail;
        set => SetProperty(ref _detail, value);
    }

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
}

public sealed class SchoolConversation : TaskMind.Apps.Utilities.ViewModelBase
{
    public SchoolConversation(
        string id,
        string name,
        string context,
        IEnumerable<SchoolConversationMessage> messages)
    {
        Id = id;
        Name = name;
        Context = context;
        Messages = new(messages);
        Messages.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(LastMessage));
            OnPropertyChanged(nameof(LastMessageTime));
        };
    }

    public string Id { get; }
    public string Name { get; }
    public string Context { get; }
    public System.Collections.ObjectModel.ObservableCollection<SchoolConversationMessage> Messages { get; }
    public string LastMessage => Messages.Count == 0 ? "Chưa có tin nhắn" : Messages[^1].Content;
    public string LastMessageTime => Messages.Count == 0 ? string.Empty : Messages[^1].Time;

    public void AddMessage(SchoolConversationMessage message) => Messages.Add(message);
}

public sealed record SchoolConversationMessage(string Sender, string Content, string Time, bool IsOutgoing);

public sealed record SchoolSubjectImportRow(string Name, string Detail);

public sealed record SchoolSubjectTeacher(string Id, string Name, string Specialization);

public sealed record SchoolTeacherTransferAudit(
    string TeacherName,
    string FromSubject,
    string ToSubject,
    string Reason,
    string TransferredAt);

public sealed record SchoolClassStudent(
    string Id,
    string StudentCode,
    string Name,
    IReadOnlyList<SchoolStudentEvaluation> Evaluations);

public sealed record SchoolStudentEvaluation(
    string Title,
    string Date,
    string Score,
    string Status,
    string Comment);
