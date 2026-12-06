using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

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

