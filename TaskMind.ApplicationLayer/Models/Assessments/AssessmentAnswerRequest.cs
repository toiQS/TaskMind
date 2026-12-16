namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     Saved answer for one question in an assessment submission.
/// <para>VI: Đáp án đã lưu của một câu hỏi trong bài nộp.</para>
/// </summary>
public sealed record AssessmentAnswerRequest(Guid QuestionId, string Answer);
