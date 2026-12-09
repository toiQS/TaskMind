using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminOrganizationsViewModel : AdminWorkflowViewModel
{
    private readonly AdminServicePackageWorkspace _packageWorkspace;

    public AdminOrganizationsViewModel() : this(new AdminServicePackageWorkspace())
    {
    }

    public AdminOrganizationsViewModel(AdminServicePackageWorkspace packageWorkspace) : base(
        "Quản lý tổ chức",
        "Duyệt hồ sơ và quản lý trạng thái công ty/trường; gói dịch vụ được quản lý tại danh mục riêng.",
        CreateItems(packageWorkspace))
    {
        _packageWorkspace = packageWorkspace ?? throw new ArgumentNullException(nameof(packageWorkspace));
        _packageWorkspace.Assignments.CollectionChanged += (_, _) => RefreshPackageDescriptions();
        _packageWorkspace.Packages.CollectionChanged += (_, _) => RefreshPackageDescriptions();
    }

    public override bool CanShowDetails => true;
    public override string DetailDashboardTitle => "Dashboard tổng quan tổ chức";
    public override string DetailDashboardDescription =>
        SelectedItem is null
            ? "Chưa chọn tổ chức."
            : $"{SelectedItem.Category} · Trạng thái: {SelectedItem.Status}";

    public override IReadOnlyList<DashboardMetric> DetailMetrics
    {
        get
        {
            if (SelectedItem is null)
                return Array.Empty<DashboardMetric>();

            var item = SelectedItem;
            if (item.Category.Contains("công ty", StringComparison.OrdinalIgnoreCase))
            {
                return
                [
                    new("Nhân sự", item.Status == "Active" ? "12" : "0", "Tài khoản Staff liên kết", "S"),
                    new("Dự án", item.Status == "Active" ? "6" : "0", "Dự án đang tham gia", "P"),
                    new("Hợp đồng", item.Status == "Active" ? "4" : "0", "Hợp đồng trao đổi Active", "H"),
                    new("Gói dịch vụ", GetPackageName(item.Id), "Gói đang áp dụng", "G"),
                    new("Doanh thu Paid", item.Status == "Active" ? "18,5 tr" : "0 tr", "Trong tháng hiện tại", "₫"),
                    new("Tài khoản Admin", item.Status == "Active" ? "1" : "0", "Admin công ty được cấp", "A")
                ];
            }

            if (item.Category.Contains("trường", StringComparison.OrdinalIgnoreCase) ||
                item.Category.Contains("cơ sở đào tạo", StringComparison.OrdinalIgnoreCase))
            {
                return
                [
                    new("Giáo viên", item.Status == "Active" ? "24" : "0", "Tài khoản Teacher liên kết", "G"),
                    new("Học viên", item.Status == "Active" ? "86" : "0", "Tài khoản Student liên kết", "H"),
                    new("Lớp học", item.Status == "Active" ? "12" : "0", "Lớp đang mở", "L"),
                    new("Gói dịch vụ", GetPackageName(item.Id), "Gói đang áp dụng", "G"),
                    new("Phân công", item.Status == "Active" ? "38" : "0", "Lịch giảng dạy", "P"),
                    new("Tài khoản Admin", item.Status == "Active" ? "1" : "0", "Admin trường được cấp", "A")
                ];
            }

            return
            [
                new("Vai trò", item.Category.Contains("Staff") ? "Staff" :
                                  item.Category.Contains("Student") ? "Student" :
                                  item.Category.Contains("Teacher") ? "Teacher" : "Thành viên",
                    "Vai trò liên kết tổ chức", "V"),
                new("Trạng thái", item.Status, "Trạng thái thành viên", "T"),
                new("Thời gian", item.TimeLabel, "Cập nhật gần nhất", "C")
            ];
        }
    }

    private string GetPackageName(Guid organizationId)
    {
        var assignment = _packageWorkspace.Assignments
            .FirstOrDefault(value => value.Id == organizationId);
        return assignment?.PackageName ?? "Chưa gán";
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
    {
        return action switch
        {
            "Phê duyệt" => item with
            {
                Status = "Active",
                Description = item.Description +
                    " · Đã xác minh; Admin công ty/trường được tự cấp cho User đăng ký.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Từ chối" => item with
            {
                Status = "Đã từ chối (Deleted)",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Tạm ngưng" => item with
            {
                Status = "Blocked",
                AvailableActions = ["Kích hoạt lại"],
                LastActionReason = reason
            },
            "Kích hoạt lại" => item with
            {
                Status = "Active",
                AvailableActions = ["Tạm ngưng"],
                LastActionReason = reason
            },
            "Ghi nhận rời tổ chức" => item with
            {
                Status = "Deactivated (IsActive=false)",
                Description = "Đã ghi LeftAtUtc và giữ bản ghi lịch sử; nếu gia nhập lại phải tạo bản ghi liên kết mới.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            _ => throw new ArgumentOutOfRangeException(nameof(action), action,
                "Thao tác tổ chức không được hỗ trợ.")
        };
    }

    private static IEnumerable<AdminWorkflowItem> CreateItems(AdminServicePackageWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        var companyAssignment = workspace.Assignments.Single(assignment => assignment.OrganizationType == "Company");
        var schoolAssignment = workspace.Assignments.Single(assignment => assignment.OrganizationType == "School");
        var companyPackage = companyAssignment.PackageName;
        var schoolPackage = schoolAssignment.PackageName;
        return
        [
            new(Guid.NewGuid(), "Công ty Ánh Dương", "Đăng ký công ty",
                "Người đăng ký: Nguyễn Minh An · MST: ***-***-921 · Email: contact@anhduong.vn",
                "Chờ duyệt", "10 phút trước", ["Phê duyệt", "Từ chối"]),
            new(Guid.NewGuid(), "Trường Công nghệ Số", "Đăng ký cơ sở đào tạo",
                "Người đăng ký: Trần Ngọc Hà · Hồ sơ đang chờ Admin hệ thống rà soát.",
                "Chờ duyệt", "50 phút trước", ["Phê duyệt", "Từ chối"]),
            new(companyAssignment.Id, "Công ty Sao Mai", "Tổ chức đã xác minh · Công ty",
                $"Đại diện: Nguyễn Hoàng Yến · Gói hiện tại: {companyPackage}",
                "Active", "Đang hoạt động", ["Tạm ngưng"]),
            new(schoolAssignment.Id, "Trung tâm Kỹ năng Mở", "Tổ chức đã xác minh · Trường",
                $"Đại diện: Phạm Quốc Bảo · Gói hiện tại: {schoolPackage}",
                "Blocked", "Đã tạm ngưng", ["Kích hoạt lại"]),
            new(Guid.NewGuid(), "Phạm Quốc Bảo", "Nhân sự · Công ty Sao Mai",
                "Ghi nhận Staff rời tổ chức; bản ghi liên kết được giữ lại làm lịch sử.",
                "Active", "Đang hoạt động", ["Ghi nhận rời tổ chức"]),
            new(Guid.NewGuid(), "Đặng Gia Hân", "Học viên · Trường Công nghệ Số",
                "Ghi nhận Student rời tổ chức; bản ghi liên kết được giữ lại làm lịch sử.",
                "Active", "Đang hoạt động", ["Ghi nhận rời tổ chức"]),
            new(Guid.NewGuid(), "Võ Ngọc Mai", "Giáo viên · Trường Công nghệ Số",
                "Ghi nhận Teacher rời tổ chức; bản ghi liên kết được giữ lại làm lịch sử.",
                "Active", "Đang hoạt động", ["Ghi nhận rời tổ chức"])
        ];
    }

    private void RefreshPackageDescriptions()
    {
        foreach (var assignment in _packageWorkspace.Assignments)
        {
            var existing = Items.FirstOrDefault(item => item.Id == assignment.Id);
            if (existing is null)
                continue;

            var descriptionPrefix = existing.Description.Split(
                " · Gói hiện tại:", StringSplitOptions.None)[0];
            var updatedDescription =
                $"{descriptionPrefix} · Gói hiện tại: {assignment.PackageName}";
            if (existing.Description == updatedDescription)
                continue;

            var updated = existing with { Description = updatedDescription };
            Items[Items.IndexOf(existing)] = updated;
        }
    }
}
