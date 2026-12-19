namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     Answers supplied when saving or submitting a learner's assessment attempt.
/// <para>VI: Gửi bài đánh giá hoặc lưu tập đáp án của người học.</para>
/// </summary>
public sealed record AssessmentSubmissionRequest(IReadOnlyList<AssessmentAnswerRequest> Answers)
{
    public Guid? SubmissionId { get; init; }
}
