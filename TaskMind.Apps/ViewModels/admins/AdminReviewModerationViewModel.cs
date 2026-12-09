using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminReviewModerationViewModel : AdminWorkflowViewModel
{
    public AdminReviewModerationViewModel() : base(
        "Kiểm duyệt đánh giá",
        "Gỡ đánh giá vi phạm; thao tác yêu cầu lý do và thông báo cho người viết.",
        [
            new(Guid.NewGuid(), "Đánh giá của Nguyễn An", "Đối tượng: Công ty Sao Mai · 1/5",
                "Nội dung có dấu hiệu vi phạm quy tắc cộng đồng; cần Admin rà soát.",
                "Active", "20 phút trước", ["Gỡ đánh giá vi phạm"]),
            new(Guid.NewGuid(), "Đánh giá của Trần Minh", "Đối tượng: User · 2/5",
                "Đánh giá bị báo cáo; kiểm tra nội dung trước khi quyết định.",
                "Active", "Hôm qua", ["Gỡ đánh giá vi phạm"])
        ])
    {
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
    {
        if (action != "Gỡ đánh giá vi phạm")
            throw new ArgumentOutOfRangeException(nameof(action), action,
                "Thao tác đánh giá không được hỗ trợ.");

        return item with
        {
            Status = "Deleted",
            Description = "Đánh giá đã được gỡ trong bản xem trước; người viết sẽ được thông báo.",
            AvailableActions = Array.Empty<string>(),
            LastActionReason = reason
        };
    }
}
