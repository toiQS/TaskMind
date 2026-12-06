using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed record UserSkillAssessmentPaper(
    string SkillName,
    int Level,
    string Title,
    IReadOnlyList<UserSkillAssessmentQuestion> Questions);

