using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolMenuItem(string Key, string Title, string Symbol);

public sealed record SchoolMetric(string Title, string Value, string Caption, string Symbol);

public sealed record SchoolActivity(string Title, string Detail, string Status, string Time);

public sealed record SchoolInformation(
    Guid RequestedByUserId,
    string Name,
    string SchoolCode,
    string EducationLevel,
    string Email,
    string Phone,
    string Street,
    string City,
    string Country,
    string MembershipPackage,
    string JoinDate,
    string VerificationStatus,
    string OperatingStatus);

public sealed record SchoolInformationDetail(string Label, string Value);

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

public sealed class SchoolStudentRecord : TaskMind.Apps.Utilities.ViewModelBase
{
    private string _name;
    private string _assignedTeacher;
    private string _academicYear;
    private string _cohort;
    private string _admissionStatus;
    private string _mentorStatus;
    private string _teacherNotes;
    private bool _isArchived;

    public SchoolStudentRecord(
        string id,
        string studentCode,
        string name,
        string assignedTeacher,
        string academicYear,
        string cohort,
        string admissionStatus,
        IEnumerable<string> registeredCourses,
        IEnumerable<SchoolStudentEvaluation>? evaluations = null,
        string email = "")
    {
        Id = id;
        StudentCode = studentCode;
        Email = email;
        _name = name;
        _assignedTeacher = assignedTeacher;
        _academicYear = academicYear;
        _cohort = cohort;
        _admissionStatus = admissionStatus;
        RegisteredCourses = new ObservableCollection<string>(registeredCourses);
        Evaluations = new ObservableCollection<SchoolStudentEvaluation>(
            evaluations ?? Array.Empty<SchoolStudentEvaluation>());
        _mentorStatus = "Đang phụ trách";
        _teacherNotes = string.Empty;
        RegisteredCourses.CollectionChanged += (_, _) => OnPropertyChanged(nameof(RegisteredCourseSummary));
    }

    public string Id { get; }
    public string StudentCode { get; }
    public string Email { get; }
    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string AssignedTeacher
    {
        get => _assignedTeacher;
        set
        {
            if (SetProperty(ref _assignedTeacher, value))
                OnPropertyChanged(nameof(HasAssignedTeacher));
        }
    }
    public bool HasAssignedTeacher => !string.IsNullOrWhiteSpace(AssignedTeacher);
    public string AcademicYear { get => _academicYear; set => SetProperty(ref _academicYear, value); }
    public string Cohort { get => _cohort; set => SetProperty(ref _cohort, value); }
    public string AdmissionStatus { get => _admissionStatus; set => SetProperty(ref _admissionStatus, value); }
    public string MentorStatus { get => _mentorStatus; set => SetProperty(ref _mentorStatus, value); }
    public string TeacherNotes { get => _teacherNotes; set => SetProperty(ref _teacherNotes, value); }
    public bool IsArchived
    {
        get => _isArchived;
        set
        {
            if (SetProperty(ref _isArchived, value))
                OnPropertyChanged(nameof(ArchiveStatus));
        }
    }
    public string ArchiveStatus => IsArchived ? "Đã lưu trữ" : "Đang quản lý";
    public ObservableCollection<string> RegisteredCourses { get; }
    public string RegisteredCourseSummary => RegisteredCourses.Count == 0
        ? "Chưa đăng ký môn học"
        : string.Join(", ", RegisteredCourses);
    public ObservableCollection<SchoolStudentEvaluation> Evaluations { get; }
}

public sealed record SchoolSubjectImportRow(string Name, string Detail);

public sealed record SchoolScheduleImportRow(
    string SubjectName,
    string TeacherName,
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity,
    bool IsRegistrationOpen);

public sealed record SchoolStudentImportRow(
    int RowNumber,
    string StudentCode,
    string Name,
    string AcademicYear,
    string Cohort,
    string AssignedTeacher,
    string AdmissionStatus,
    string RegisteredCourses);

public sealed record SchoolSubjectTeacher(string Id, string Name, string Specialization);

public sealed record SchoolTeacherTransferAudit(
    string TeacherName,
    string FromSubject,
    string ToSubject,
    string Reason,
    string TransferredAt);

public sealed class SchoolCourseOffering : TaskMind.Apps.Utilities.ViewModelBase
{
    private bool _isRegistrationOpen;

    public SchoolCourseOffering(
        string id,
        string subjectName,
        string teacherName,
        string scheduleDays,
        string startTime,
        string endTime,
        string location,
        int capacity,
        bool isRegistrationOpen)
    {
        Id = id;
        SubjectName = subjectName;
        TeacherName = teacherName;
        ScheduleDays = scheduleDays;
        StartTime = startTime;
        EndTime = endTime;
        Location = location;
        Capacity = capacity;
        _isRegistrationOpen = isRegistrationOpen;
    }

    public string Id { get; }
    public string SubjectName { get; }
    public string TeacherName { get; }
    public string ScheduleDays { get; }
    public string StartTime { get; }
    public string EndTime { get; }
    public string Location { get; }
    public int Capacity { get; }
    public string TimeRange => $"{StartTime} – {EndTime}";
    public string ScheduleSummary => $"{ScheduleDays} · {TimeRange} · {Location}";

    public bool IsRegistrationOpen
    {
        get => _isRegistrationOpen;
        set
        {
            if (SetProperty(ref _isRegistrationOpen, value))
            {
                OnPropertyChanged(nameof(RegistrationStatus));
                OnPropertyChanged(nameof(RegistrationActionLabel));
            }
        }
    }

    public string RegistrationStatus => IsRegistrationOpen ? "Đang mở đăng ký" : "Chưa mở đăng ký";
    public string RegistrationActionLabel => IsRegistrationOpen ? "Đóng đăng ký" : "Mở đăng ký";
}

public sealed record SchoolClassStudent(
    string Id,
    string StudentCode,
    string Name,
    IReadOnlyList<SchoolStudentEvaluation> Evaluations,
    string Email = "");

public sealed record SchoolStudentEvaluation(
    string Title,
    string Date,
    string Score,
    string Status,
    string Comment);
