using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed record UserSkillAssessmentRequest(
    Guid Id,
    string SkillName,
    string Category,
    string RequestType,
    int TargetLevel,
    int? CurrentLevel,
    string SubmittedAt);

