namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     An assessment question and its answer options.
/// <para>VI: Câu hỏi và lựa chọn trả lời trong bài đánh giá.</para>
/// </summary>
public sealed record AssessmentQuestionResult(Guid Id, string Prompt, IReadOnlyList<string> Options, int Order);
