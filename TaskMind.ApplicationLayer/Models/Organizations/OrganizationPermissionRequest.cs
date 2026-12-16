namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Recruitment permission assigned to a staff member.
/// <para>VI: Quyền quản lý tuyển dụng được cấp cho nhân viên.</para>
/// </summary>
public sealed record OrganizationPermissionRequest(bool CanManageRecruitment);
