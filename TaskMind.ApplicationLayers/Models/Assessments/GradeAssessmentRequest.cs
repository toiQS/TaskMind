namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     Score and grader feedback for an assessment submission.
/// <para>VI: Điểm số và nhận xét của người chấm dành cho bài nộp.</para>
/// </summary>
public sealed record GradeAssessmentRequest(decimal Score, string Feedback);
