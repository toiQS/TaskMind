namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Invitation details for adding a member to a company or school.
/// <para>VI: Lời mời thành viên vào công ty hoặc trường học.</para>
/// </summary>
public sealed record OrganizationMemberRequest(string Email, string MemberType, string? Role);
