using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolScheduleImportRow(
    string SubjectName,
    string TeacherName,
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity,
    bool IsRegistrationOpen);

