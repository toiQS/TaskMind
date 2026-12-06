using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AdminAssessmentSubmission(
    string Id,
    string UserName,
    string AssessmentTitle,
    string Skill,
    string SkillLevel,
    string SubmittedAt,
    string AnswerSummary,
    decimal? Score = null,
    string? Feedback = null,
    IReadOnlyList<AdminAssessmentFile>? AttachedFiles = null,
    bool RequiresFileReview = false)
{
    public IReadOnlyList<AdminAssessmentFile> Files =>
        AttachedFiles ?? Array.Empty<AdminAssessmentFile>();
    public bool CanGrade => !RequiresFileReview ||
                            (Files.Count > 0 && Files.All(file => file.IsReadable));
    public bool IsGraded => Score.HasValue;
    public string Status => IsGraded ? $"Đã chấm · {Score:0.##}/10" : "Chờ Admin chấm";
    public string FeedbackLabel => Feedback ?? string.Empty;
}

