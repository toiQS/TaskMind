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
        var companyAssignment = workspace.Assignments.Single(assignment => assignment.Id == "COMP-002");
        var schoolAssignment = workspace.Assignments.Single(assignment => assignment.Id == "SCHOOL-002");
        var companyPackage = companyAssignment.PackageName;
        var schoolPackage = schoolAssignment.PackageName;
        return
        [
            new("COMP-001", "Công ty Ánh Dương", "Đăng ký công ty",
                "Người đăng ký: Nguyễn Minh An · MST: ***-***-921 · Email: contact@anhduong.vn",
                "Chờ duyệt", "10 phút trước", ["Phê duyệt", "Từ chối"]),
            new("SCHOOL-001", "Trường Công nghệ Số", "Đăng ký cơ sở đào tạo",
                "Người đăng ký: Trần Ngọc Hà · Hồ sơ đang chờ Admin hệ thống rà soát.",
                "Chờ duyệt", "50 phút trước", ["Phê duyệt", "Từ chối"]),
            new("COMP-002", "Công ty Sao Mai", "Tổ chức đã xác minh",
                $"Đại diện: Nguyễn Hoàng Yến · Gói hiện tại: {companyPackage}",
                "Active", "Đang hoạt động", ["Tạm ngưng"]),
            new("SCHOOL-002", "Trung tâm Kỹ năng Mở", "Tổ chức đã xác minh",
                $"Đại diện: Phạm Quốc Bảo · Gói hiện tại: {schoolPackage}",
                "Blocked", "Đã tạm ngưng", ["Kích hoạt lại"]),
            new("STAFF-102", "Phạm Quốc Bảo", "Nhân sự · Công ty Sao Mai",
                "Ghi nhận Staff rời tổ chức; bản ghi liên kết được giữ lại làm lịch sử.",
                "Active", "Đang hoạt động", ["Ghi nhận rời tổ chức"]),
            new("STUDENT-205", "Đặng Gia Hân", "Học viên · Trường Công nghệ Số",
                "Ghi nhận Student rời tổ chức; bản ghi liên kết được giữ lại làm lịch sử.",
                "Active", "Đang hoạt động", ["Ghi nhận rời tổ chức"]),
            new("TEACHER-081", "Võ Ngọc Mai", "Giáo viên · Trường Công nghệ Số",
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
