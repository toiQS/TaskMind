namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Organization management record displayed in the administrator console.
/// <para>VI: Hồ sơ quản lý tổ chức hiển thị trong trang quản trị.</para>
/// </summary>
public sealed record OrganizationManagementResult(Guid Id, string Name, string OrganizationType, string Status, DateTimeOffset UpdatedAt);
