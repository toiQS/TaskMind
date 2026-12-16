namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     Assessment submission details and grading status.
/// <para>VI: Bài nộp và trạng thái chấm điểm.</para>
/// </summary>
public sealed record AssessmentSubmissionResult(Guid Id, Guid AssessmentId, string Status, decimal? Score, DateTimeOffset? SubmittedAt);
