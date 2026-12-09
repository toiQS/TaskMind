using System.Collections.ObjectModel;
using System.Globalization;

namespace TaskMind.Apps.Models.Admins;

public sealed class AdminServicePackageWorkspace
{
    public AdminServicePackageWorkspace()
    {
        var starterPackageId = Guid.NewGuid();
        Packages =
        [
            new(starterPackageId, "Starter", "Both", 0m, "Monthly",
                ["Hồ sơ tổ chức", "Báo cáo cơ bản", "1 quản trị viên"], true),
            new(Guid.NewGuid(), "Growth", "Company", 1_490_000m, "Monthly",
                ["Quản lý dự án nâng cao", "Báo cáo hoạt động", "5 quản trị viên"], true),
            new(Guid.NewGuid(), "Campus", "School", 990_000m, "Monthly",
                ["Quản lý lớp học", "Quản lý giảng viên", "Báo cáo đào tạo"], true),
            new(Guid.NewGuid(), "Enterprise", "Both", 4_900_000m, "Yearly",
                ["Không giới hạn dự án", "Báo cáo nâng cao", "Hỗ trợ ưu tiên"], true),
            new(Guid.NewGuid(), "Legacy", "Both", 590_000m, "Monthly",
                ["Quyền lợi gói cũ"], false)
        ];

        Assignments =
        [
            new(Guid.NewGuid(), "Công ty Sao Mai", "Company", starterPackageId, "Starter", "Active"),
            new(Guid.NewGuid(), "Trung tâm Kỹ năng Mở", "School", starterPackageId, "Starter", "Blocked")
        ];
    }

    public ObservableCollection<AdminServicePackage> Packages { get; }
    public ObservableCollection<AdminOrganizationPackageAssignment> Assignments { get; }
    public ObservableCollection<AdminServicePackageAuditEntry> AuditEntries { get; } = [];

    public AdminServicePackage? FindPackage(Guid packageId) =>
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
