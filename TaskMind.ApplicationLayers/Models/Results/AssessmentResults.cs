using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Assessment
/// <summary>
///     An assessment question and its answer options.
/// <para>VI: Câu hỏi và lựa chọn trả lời trong bài đánh giá.</para>
/// </summary>
public sealed record AssessmentQuestionResult(Guid Id, string Prompt, IReadOnlyList<string> Options, int Order);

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

/// <summary>
///     Assessment submission details and grading status.
/// <para>VI: Bài nộp và trạng thái chấm điểm.</para>
/// </summary>
public sealed record AssessmentSubmissionResult(Guid Id, Guid AssessmentId, string Status, decimal? Score, DateTimeOffset? SubmittedAt);
#endregion

#region Certificate
/// <summary>
///     Credential issued after an assessment or skill level has been verified.
/// <para>VI: Chứng chỉ được cấp sau khi xác minh bài đánh giá hoặc cấp độ kỹ năng.</para>
/// </summary>
public sealed record CertificateResult(Guid Id, string Title, string VerificationCode, DateTimeOffset IssuedAt, string Status);
#endregion
