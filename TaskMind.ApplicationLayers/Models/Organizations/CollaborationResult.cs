namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Collaboration proposal and decision state shared by company and school workspaces.
/// <para>VI: Đề xuất hợp tác và trạng thái quyết định dùng chung giữa không gian công ty và
///     trường học.</para>
/// </summary>
public sealed record CollaborationResult(Guid Id, Guid OrganizationId, string OrganizationName, string Purpose, string Status, DateTimeOffset CreatedAt);
