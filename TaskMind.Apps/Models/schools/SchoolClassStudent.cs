using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolClassStudent(
    string Id,
    string StudentCode,
    string Name,
    IReadOnlyList<SchoolStudentEvaluation> Evaluations,
    string Email = "");

