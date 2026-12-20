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
        Array.Empty<AdminWorkflowItem>())
    {
        _packageWorkspace = packageWorkspace ?? throw new ArgumentNullException(nameof(packageWorkspace));
        _packageWorkspace.Assignments.Clear();
        _packageWorkspace.Assignments.CollectionChanged += (_, _) => RefreshPackageDescriptions();
        _packageWorkspace.Packages.CollectionChanged += (_, _) => RefreshPackageDescriptions();
        _ = LoadOrganizationsAsync();
    }

    public override bool CanShowDetails => true;
    public override string DetailDashboardTitle => "Dashboard tổng quan tổ chức";
    public override string DetailDashboardDescription =>
        SelectedItem is null
            ? "Chưa chọn tổ chức."
            : $"{SelectedItem.Category} · Trạng thái: {SelectedItem.Status}";

    public override IReadOnlyList<DashboardMetric> DetailMetrics
    {
        get => Array.Empty<DashboardMetric>();
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
        => throw new InvalidOperationException("Thao tác tổ chức phải được lưu qua API.");

    protected override async Task<AdminWorkflowItem> ApplyWorkflowActionAsync(
        AdminWorkflowItem item, string action, string reason, string supplement)
    {
        var type = item.Category.EndsWith("Company", StringComparison.Ordinal)
            ? "company"
            : item.Category.EndsWith("School", StringComparison.Ordinal) ? "school" : null;
        if (item.Category.StartsWith("Registration", StringComparison.Ordinal) && type is not null)
        {
            var decision = action == "Phê duyệt" ? "approve" : "reject";
            var body = decision == "reject" ? new { Reason = reason } : null;
            await AdminApiSupport.PostDataAsync<AdminApiSupport.OperationResult>(
                $"admin/{type}-registration-requests/{item.Id}/{decision}", body);
            return item with
            {
                Status = decision == "approve" ? "Approved" : "Rejected",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            };
        }

        if (type is not null && (action is "Tạm ngưng" or "Kích hoạt lại"))
        {
            var status = action == "Kích hoạt lại" ? "Active" : "Blocked";
            var updated = await AdminApiSupport.PatchDataAsync<AdminApiSupport.OrganizationManagementDto>(
                $"admin/organizations/{item.Id}/status", new { Status = status, Reason = reason });
            return ToWorkflowItem(updated);
        }

        throw new InvalidOperationException("API hiện không hỗ trợ thao tác này cho tổ chức.");
    }

    protected override Task RefreshItemsAfterActionAsync() => LoadOrganizationsAsync();

    private async Task LoadOrganizationsAsync()
    {
        try
        {
            var companyRequests = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.OrganizationDto>>(
                "admin/company-registration-requests?status=Pending&page=1&pageSize=100");
            var schoolRequests = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.OrganizationDto>>(
                "admin/school-registration-requests?status=Pending&page=1&pageSize=100");
            var organizations = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.OrganizationManagementDto>>(
                "admin/organizations?page=1&pageSize=100");
            await Task.WhenAll(companyRequests, schoolRequests, organizations);

            var items = companyRequests.Result.Items.Select(item => ToRegistrationItem(item, "Company"))
                .Concat(schoolRequests.Result.Items.Select(item => ToRegistrationItem(item, "School")))
                .Concat(organizations.Result.Items.Select(ToWorkflowItem))
                .ToArray();
            ReplaceItems(items);
            SetDataNotice($"Đã tải {items.Length} hồ sơ và tổ chức từ API.");
        }
        catch (Exception exception)
        {
            ReplaceItems(Array.Empty<AdminWorkflowItem>());
            SetDataNotice($"Không thể tải tổ chức từ API: {exception.Message}");
        }
    }

    private static AdminWorkflowItem ToRegistrationItem(
        AdminApiSupport.OrganizationDto organization, string type) =>
        new(organization.Id, organization.Name, $"Registration · {type}",
            $"{organization.Email} · {organization.Phone}", organization.Status,
            string.Empty, ["Phê duyệt", "Từ chối"]);

    private static AdminWorkflowItem ToWorkflowItem(AdminApiSupport.OrganizationManagementDto organization)
    {
        var type = organization.OrganizationType;
        var actions = organization.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)
            ? new[] { "Tạm ngưng" }
            : new[] { "Kích hoạt lại" };
        return new AdminWorkflowItem(
            organization.Id, organization.Name, $"Organization · {type}",
            "Trạng thái tổ chức được lấy từ API.", organization.Status,
            organization.UpdatedAt.ToLocalTime().ToString("g"), actions);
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
