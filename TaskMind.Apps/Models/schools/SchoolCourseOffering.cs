using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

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

