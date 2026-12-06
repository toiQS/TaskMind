using System.Collections.ObjectModel;
using System.Globalization;

namespace TaskMind.Apps.Models.Admins;

public sealed record AdminServicePackage(
    string Id,
    string Name,
    string AppliesTo,
    decimal Price,
    string BillingCycle,
    IReadOnlyList<string> Benefits,
    bool IsActive)
{
    public string AppliesToLabel => AppliesTo switch
    {
        "Company" => "Cơ sở việc làm",
        "School" => "Cơ sở giảng dạy",
        "Both" => "Công ty và trường",
        _ => AppliesTo
    };

    public string BillingCycleLabel => BillingCycle switch
    {
        "Monthly" => "Hàng tháng",
        "Quarterly" => "Hàng quý",
        "Yearly" => "Hàng năm",
        _ => BillingCycle
    };

    public string PriceLabel => $"{Price.ToString("N0", CultureInfo.CurrentCulture)} VND";
    public string StatusLabel => IsActive ? "Đang hoạt động" : "Ngừng kinh doanh";
    public string DetailsLabel => $"{AppliesToLabel} · {BillingCycleLabel} · {StatusLabel}";
    public string BenefitsLabel => string.Join(" · ", Benefits);
}

