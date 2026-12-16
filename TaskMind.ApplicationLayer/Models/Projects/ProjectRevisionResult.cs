namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Project source revision details and review state.
/// <para>VI: Thông tin bản sửa đổi mã nguồn dự án và trạng thái xem xét.</para>
/// </summary>
public sealed record ProjectRevisionResult(Guid Id, string Version, string Author, string Status, DateTimeOffset CreatedAt);
