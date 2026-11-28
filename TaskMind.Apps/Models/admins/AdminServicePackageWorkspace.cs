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

public sealed record AdminOrganizationPackageAssignment(
    string Id,
    string Name,
    string OrganizationType,
    string PackageId,
    string PackageName,
    string Status,
    string? LastActionReason = null)
{
    public string OrganizationTypeLabel => OrganizationType switch
    {
        "Company" => "Cơ sở việc làm",
        "School" => "Cơ sở giảng dạy",
        _ => OrganizationType
    };
}

public sealed record AdminServicePackageAuditEntry(
    DateTime OccurredAtUtc,
    string Action,
    string Target,
    string Reason)
{
    public string EntryLabel =>
        $"{OccurredAtUtc.ToLocalTime():dd/MM HH:mm} · {Action} · {Target}: {Reason}";
}

public sealed class AdminServicePackageWorkspace
{
    public AdminServicePackageWorkspace()
    {
        Packages =
        [
            new("PKG-STARTER", "Starter", "Both", 0m, "Monthly",
                ["Hồ sơ tổ chức", "Báo cáo cơ bản", "1 quản trị viên"], true),
            new("PKG-GROWTH", "Growth", "Company", 1_490_000m, "Monthly",
                ["Quản lý dự án nâng cao", "Báo cáo hoạt động", "5 quản trị viên"], true),
            new("PKG-CAMPUS", "Campus", "School", 990_000m, "Monthly",
                ["Quản lý lớp học", "Quản lý giảng viên", "Báo cáo đào tạo"], true),
            new("PKG-ENTERPRISE", "Enterprise", "Both", 4_900_000m, "Yearly",
                ["Không giới hạn dự án", "Báo cáo nâng cao", "Hỗ trợ ưu tiên"], true),
            new("PKG-LEGACY", "Legacy", "Both", 590_000m, "Monthly",
                ["Quyền lợi gói cũ"], false)
        ];

        Assignments =
        [
            new("COMP-002", "Công ty Sao Mai", "Company", "PKG-STARTER", "Starter", "Active"),
            new("SCHOOL-002", "Trung tâm Kỹ năng Mở", "School", "PKG-STARTER", "Starter", "Blocked")
        ];
    }

    public ObservableCollection<AdminServicePackage> Packages { get; }
    public ObservableCollection<AdminOrganizationPackageAssignment> Assignments { get; }
    public ObservableCollection<AdminServicePackageAuditEntry> AuditEntries { get; } = [];

    public AdminServicePackage? FindPackage(string packageId) =>
        Packages.FirstOrDefault(package => package.Id == packageId);

    public void UpdatePackage(AdminServicePackage updatedPackage)
    {
        var existing = Packages.FirstOrDefault(package => package.Id == updatedPackage.Id);
        if (existing is null)
            throw new InvalidOperationException($"Không tìm thấy gói dịch vụ {updatedPackage.Id}.");

        Packages[Packages.IndexOf(existing)] = updatedPackage;

        foreach (var assignment in Assignments.Where(item => item.PackageId == updatedPackage.Id).ToArray())
        {
            var updatedAssignment = assignment with { PackageName = updatedPackage.Name };
            Assignments[Assignments.IndexOf(assignment)] = updatedAssignment;
        }
    }

    public void UpdateAssignment(AdminOrganizationPackageAssignment updatedAssignment)
    {
        var existing = Assignments.FirstOrDefault(item => item.Id == updatedAssignment.Id);
        if (existing is null)
            throw new InvalidOperationException($"Không tìm thấy tổ chức {updatedAssignment.Id}.");

        Assignments[Assignments.IndexOf(existing)] = updatedAssignment;
    }
}
