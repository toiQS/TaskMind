namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Fields used to create or update a service package.
/// <para>VI: Tạo hoặc cập nhật gói dịch vụ.</para>
/// </summary>
public sealed record ServicePackageRequest(string Name, string Description, decimal Price, string BillingPeriod, bool IsActive);
