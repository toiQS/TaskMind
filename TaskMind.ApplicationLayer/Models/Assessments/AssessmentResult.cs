namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     An assessment or test assigned to a learner.
/// <para>VI: Bài đánh giá hoặc bài kiểm tra được phân công cho người học.</para>
/// </summary>
public sealed record AssessmentResult(
    Guid Id,
    string Title,
    string Category,
    int QuestionCount,
    DateTimeOffset? DueAt,
    string Status,
    string Description = "");
