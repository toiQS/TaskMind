namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Evaluates a student against class or project criteria.
/// <para>VI: Đánh giá học viên theo tiêu chí của lớp học hoặc dự án.</para>
/// </summary>
public sealed record StudentEvaluationRequest(Guid StudentId, string Criteria, decimal Score, string Feedback);
