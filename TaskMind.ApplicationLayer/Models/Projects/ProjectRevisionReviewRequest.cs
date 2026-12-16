namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Review decision and feedback for a submitted project revision.
/// <para>VI: Quyết định đánh giá và phản hồi cho bản sửa đổi dự án đã gửi.</para>
/// </summary>
public sealed record ProjectRevisionReviewRequest(bool Approved, string Comment);
