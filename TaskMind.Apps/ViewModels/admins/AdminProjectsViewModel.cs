using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminProjectsViewModel : AdminWorkflowViewModel
{
    public AdminProjectsViewModel() : base(
        "Quản lý dự án",
        "Giám sát dự án và dùng quyền Admin để tạm dừng, hủy hoặc gỡ thành viên khi cần.",
        [
            new(Guid.NewGuid(), "Nền tảng học tập mở", "Company · InProgress",
                "Chủ sở hữu: Công ty Sao Mai · Thành viên đang hoạt động: 8",
                "InProgress", "20 phút trước",
                ["Buộc tạm dừng", "Buộc hủy", "Gỡ thành viên: Nguyễn An"]),
            new(Guid.NewGuid(), "Ứng dụng GreenTech", "OpenSource · Paused",
                "Dự án đang tạm dừng; chưa có yêu cầu trao đổi thương mại.",
                "Paused", "1 giờ trước",
                ["Buộc hủy", "Gỡ thành viên: Lê Bình"]),
            new(Guid.NewGuid(), "Cộng đồng .NET", "School · Completed",
                "Dự án đã hoàn tất; không cho phép thêm thành viên mới.",
                "Completed", "Hôm qua", Array.Empty<string>())
        ])
    {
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
}
