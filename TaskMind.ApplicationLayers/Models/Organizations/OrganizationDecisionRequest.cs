namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>
///     Reason recorded when an administrator rejects a registration or nomination.
/// <para>VI: Lý do được lưu khi quản trị viên từ chối đăng ký hoặc đề cử.</para>
/// </summary>
public sealed record OrganizationDecisionRequest(string Reason);
