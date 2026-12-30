namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Details of a company or school organization.
/// <para>VI: Thông tin tổ chức công ty hoặc trường học.</para>
/// </summary>
public sealed record OrganizationResult(Guid Id, string Name, string OrganizationType, string Email, string Phone, string Status);
