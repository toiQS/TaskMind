namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Fields used to create or update basic company or school information.
/// <para>VI: Tạo hoặc cập nhật thông tin cơ bản của công ty/trường học.</para>
/// </summary>
public sealed record OrganizationRequest(string Name, string Email, string Phone, string Address, string Description);
