using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed record TeacherScheduleEntry(
    Guid Id,
    string Title,
    string Type,
    DateTime Date,
    string Time,
    string Location,
    string RelatedClass,
    bool IsSchoolClass = false)
{
    public bool CanRemove => !IsSchoolClass;
}

