using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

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
        Students = new ObservableCollection<SchoolClassStudent>(
            students ?? Array.Empty<SchoolClassStudent>());
        SubjectTeachers = new ObservableCollection<SchoolSubjectTeacher>(
            subjectTeachers ?? Array.Empty<SchoolSubjectTeacher>());
        Teachers.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoTeachers));
        SubjectTeachers.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoTeachers));
        Students.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(StudentCount));
            OnPropertyChanged(nameof(StudentCountLabel));
            OnPropertyChanged(nameof(HasStudents));
            OnPropertyChanged(nameof(HasNoStudents));
        };
    }

    public string Id { get; }
    public ObservableCollection<string> Teachers { get; }
    public bool HasNoTeachers => Teachers.Count == 0 && SubjectTeachers.Count == 0;
    public ObservableCollection<SchoolClassStudent> Students { get; }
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

