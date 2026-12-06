using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed record TeacherClassStudent(
    string Id,
    string StudentCode,
    string Name,
    IReadOnlyList<TeacherStudentEvaluation> Evaluations);

