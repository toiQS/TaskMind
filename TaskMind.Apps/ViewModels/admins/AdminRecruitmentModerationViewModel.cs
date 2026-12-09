using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminRecruitmentModerationViewModel : AdminWorkflowViewModel
{
    public AdminRecruitmentModerationViewModel() : base(
        "Kiểm duyệt tuyển dụng",
        "Hủy tin tuyển dụng vi phạm; ghi lý do và thông báo cho công ty theo nghiệp vụ.",
        [
            new(Guid.NewGuid(), "Kỹ sư phần mềm", "Công ty Sao Mai · Open",
                "Tin tuyển dụng bị báo cáo và đang chờ Admin hệ thống rà soát.",
                "Open", "45 phút trước", ["Hủy tin vi phạm"]),
            new(Guid.NewGuid(), "Thực tập sinh dữ liệu", "Công ty Ánh Dương · Open",
                "Có nội dung cần kiểm tra trước khi tiếp tục hiển thị.",
                "Open", "Hôm nay", ["Hủy tin vi phạm"])
        ])
    {
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
    {
        if (action != "Hủy tin vi phạm" || item.Status != "Open")
            throw new ArgumentOutOfRangeException(nameof(action), action,
                "Chỉ tin tuyển dụng đang mở mới có thể bị Admin hủy.");

        return item with
        {
            Status = "Cancelled",
            Description = "Tin đã bị hủy trong bản xem trước; công ty sẽ được thông báo.",
            AvailableActions = Array.Empty<string>(),
            LastActionReason = reason
        };
    }
}
