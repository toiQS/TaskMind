using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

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

