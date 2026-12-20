using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminReviewModerationViewModel : AdminWorkflowViewModel
{
    public AdminReviewModerationViewModel() : base(
        "Kiểm duyệt đánh giá",
        "Gỡ đánh giá vi phạm; thao tác yêu cầu lý do và thông báo cho người viết.",
        Array.Empty<AdminWorkflowItem>())
    {
        SetDataNotice("API có thao tác gỡ review nhưng không có API danh sách/hàng đợi review dành cho Admin; không hiển thị dữ liệu mẫu.");
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
        => throw new InvalidOperationException("Thao tác đánh giá phải được lưu qua API.");

    protected override async Task<AdminWorkflowItem> ApplyWorkflowActionAsync(
        AdminWorkflowItem item, string action, string reason, string supplement)
    {
        if (action != "Gỡ đánh giá vi phạm")
            throw new InvalidOperationException("Thao tác đánh giá không được hỗ trợ.");
        await AdminApiSupport.PostDataAsync<AdminApiSupport.OperationResult>(
            $"admin/reviews/{item.Id}/removal", new { Reason = reason });
        return item with { Status = "Deleted", AvailableActions = Array.Empty<string>(), LastActionReason = reason };
    }
}
