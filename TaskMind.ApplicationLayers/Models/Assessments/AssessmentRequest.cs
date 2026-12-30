namespace TaskMind.ApplicationLayer.Models.Assessments;

/// <summary>
///     Fields used to create or update an assessment and its due date.
/// <para>VI: Tạo hoặc cập nhật bài đánh giá và cấu hình thời hạn.</para>
/// </summary>
public sealed record AssessmentRequest(string Title, string Description, string Category, DateTimeOffset? DueAt);
