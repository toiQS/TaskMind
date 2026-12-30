namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     A service package managed by the platform and assigned to organizations.
/// <para>VI: Gói dịch vụ được quản lý và gán cho tổ chức.</para>
/// </summary>
public sealed record ServicePackageResult(Guid Id, string Name, decimal Price, string BillingPeriod, bool IsActive);
