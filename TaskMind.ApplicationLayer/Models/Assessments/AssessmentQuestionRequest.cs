namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     Fields used to add a multiple-choice question to an assessment.
/// <para>VI: Thêm câu hỏi trắc nghiệm vào bài đánh giá.</para>
/// </summary>
public sealed record AssessmentQuestionRequest(string Prompt, IReadOnlyList<string> Options, int CorrectOptionIndex, int Points);
