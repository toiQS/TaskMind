using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AdminAssessmentPaper(
    string Id,
    string Title,
    string Skill,
    string SkillLevel,
    int DurationMinutes,
    IReadOnlyList<AdminAssessmentQuestion> Questions,
    bool IsActive)
{
    public string QuestionTypeSummary => string.Join(" · ",
        Questions.Select(question => question.Type).Distinct(StringComparer.Ordinal));
    public string QuestionCountLabel => $"{Questions.Count} câu";
    public string AssignmentLabel => IsActive
        ? $"Tự động giao ngẫu nhiên · {SkillLevel}"
        : "Đang tạm đóng";
}

