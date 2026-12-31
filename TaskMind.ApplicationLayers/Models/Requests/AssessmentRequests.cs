using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Assessment
/// <summary>
///     Saved answer for one question in an assessment submission.
/// <para>VI: Đáp án đã lưu của một câu hỏi trong bài nộp.</para>
/// </summary>
public sealed record AssessmentAnswerRequest(Guid QuestionId, string Answer);

/// <summary>
///     Fields used to add a multiple-choice question to an assessment.
/// <para>VI: Thêm câu hỏi trắc nghiệm vào bài đánh giá.</para>
/// </summary>
public sealed record AssessmentQuestionRequest(string Prompt, IReadOnlyList<string> Options, int CorrectOptionIndex, int Points);

/// <summary>
///     Fields used to create or update an assessment and its due date.
/// <para>VI: Tạo hoặc cập nhật bài đánh giá và cấu hình thời hạn.</para>
/// </summary>
public sealed record AssessmentRequest(string Title, string Description, string Category, DateTimeOffset? DueAt);

/// <summary>
///     Answers supplied when saving or submitting a learner's assessment attempt.
/// <para>VI: Gửi bài đánh giá hoặc lưu tập đáp án của người học.</para>
/// </summary>
public sealed record AssessmentSubmissionRequest(IReadOnlyList<AssessmentAnswerRequest> Answers)
{
    public Guid? SubmissionId { get; init; }
}
#endregion

#region Grade
/// <summary>
///     Score and grader feedback for an assessment submission.
/// <para>VI: Điểm số và nhận xét của người chấm dành cho bài nộp.</para>
/// </summary>
public sealed record GradeAssessmentRequest(decimal Score, string Feedback);
#endregion
