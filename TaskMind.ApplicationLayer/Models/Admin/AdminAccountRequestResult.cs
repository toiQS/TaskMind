namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Account access request and its review status.
/// <para>VI: Yêu cầu truy cập tài khoản và trạng thái xét duyệt.</para>
/// </summary>
public sealed record AdminAccountRequestResult(Guid Id, string Email, string DisplayName, string RequestedRole, string Status, DateTimeOffset CreatedAt);
