using System.Collections.ObjectModel;

namespace TaskMind.Apps.Models.Schools;

public sealed record SchoolStudentEvaluation(
    string Title,
    string Date,
    string Score,
    string Status,
    string Comment);
