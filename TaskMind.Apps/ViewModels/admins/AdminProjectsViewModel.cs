using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminProjectsViewModel : AdminWorkflowViewModel
{
    public AdminProjectsViewModel() : base(
        "Quản lý dự án",
        "Giám sát dự án và dùng quyền Admin để tạm dừng, hủy hoặc gỡ thành viên khi cần.",
        Array.Empty<AdminWorkflowItem>())
    {
        _ = LoadProjectSummaryAsync();
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
    {
        return action switch
        {
            "Buộc tạm dừng" => item with
            {
                Status = "Paused",
                Description = $"{item.Description} · Thành viên sẽ được thông báo theo nghiệp vụ.",
                AvailableActions = ["Buộc hủy", .. item.AvailableActions.Where(
                    itemAction => itemAction.StartsWith("Gỡ thành viên:", StringComparison.Ordinal))],
                LastActionReason = reason
            },
            "Buộc hủy" => item with
            {
                Status = "Cancelled",
                Description = $"{item.Description} · Thành viên sẽ được thông báo theo nghiệp vụ.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            _ when action.StartsWith("Gỡ thành viên:", StringComparison.Ordinal) =>
                item with
                {
                    Description = $"{item.Description} · {action}; lưu trạng thái Leave/LeftAt, không xóa lịch sử; thành viên được thông báo.",
                    AvailableActions = item.AvailableActions
                        .Where(itemAction => itemAction != action)
                        .ToArray(),
                    LastActionReason = reason
                },
            _ => throw new ArgumentOutOfRangeException(nameof(action), action,
                "Thao tác dự án không được hỗ trợ.")
        };
    }

    private async Task LoadProjectSummaryAsync()
    {
        try
        {
            var dashboard = await AdminApiSupport.GetDataAsync<AdminApiSupport.DashboardDto>(
                "admin/dashboard/projects");
            ReplaceItems(dashboard.Metrics.Select(metric => new AdminWorkflowItem(
                Guid.Empty,
                metric.Label,
                "Project totals",
                metric.Trend,
                metric.Value,
                string.Empty,
                Array.Empty<string>())).ToArray());
            SetDataNotice("Đang hiển thị số lượng dự án theo trạng thái từ API. API hiện không cung cấp danh sách dự án quản trị.");
        }
        catch (Exception exception)
        {
            ReplaceItems(Array.Empty<AdminWorkflowItem>());
            SetDataNotice($"Không thể tải tổng hợp dự án từ API: {exception.Message}");
        }
    }
}
