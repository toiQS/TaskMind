namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     An organization member, their membership status and access role.
/// <para>VI: Thành viên tổ chức cùng trạng thái và quyền truy cập.</para>
/// </summary>
public sealed record OrganizationMemberResult(
    Guid UserId, string DisplayName, string Email, string MemberType, string Status,
    string? DepartmentRole = null);
