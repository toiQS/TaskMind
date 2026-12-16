namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Changes an organization's status and records an optional reason.
/// <para>VI: Thay đổi trạng thái tổ chức và lưu lý do tùy chọn.</para>
/// </summary>
public sealed record OrganizationStatusRequest(string Status, string Reason);
