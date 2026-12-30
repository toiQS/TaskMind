namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Student evaluation score and teacher feedback for a course or project.
/// <para>VI: Điểm đánh giá và phản hồi của giáo viên cho học viên trong khóa học hoặc dự án.</para>
/// </summary>
public sealed record StudentEvaluationResult(Guid Id, Guid StudentId, string StudentName, decimal Score, string Feedback, DateTimeOffset EvaluatedAt);
