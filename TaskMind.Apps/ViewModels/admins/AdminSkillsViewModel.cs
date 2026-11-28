using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminSkillsViewModel : AdminWorkflowViewModel
{
    private static readonly string[] SkillCategories =
    [
        "ProgrammingLanguage",
        "Framework",
        "SoftSkill",
        "Tool",
        "Other"
    ];

    public AdminSkillsViewModel() : base(
        "Quản lý kỹ năng",
        "Quản lý danh mục kỹ năng, đề xuất mới và các yêu cầu phản ánh cần Admin xem xét.",
        [
            new("SKILL-REQ-001", "Phân tích dữ liệu", "Đề xuất kỹ năng · Tool",
                "Đề xuất mới từ tổ chức; cần duyệt hoặc loại khỏi danh mục.",
                "Chờ duyệt", "35 phút trước", ["Duyệt đề xuất", "Từ chối đề xuất"]),
            new("SKILL-001", "C# nâng cao", "Danh mục kỹ năng · Framework",
                "Kỹ năng đã duyệt; có thể liên kết với kỹ năng liên quan.",
                "Approved", "Đang hoạt động", ["Liên kết kỹ năng liên quan"]),
            new("REFLECTION-001", "Kỹ năng giao tiếp · Nguyễn An", "Phản ánh công ty · Down",
                "Đề nghị hạ cấp đang chờ Admin xem xét. Chấp nhận sẽ chuyển sang kiểm tra, chưa hạ cấp ngay.",
                "PendingAdminReview", "1 giờ trước",
                ["Chấp nhận để kiểm tra", "Bỏ qua yêu cầu"]),
            new("LEVEL-UP-001", "C# · Lê Minh", "Yêu cầu nâng cấp · Endorsement",
                "Yêu cầu đang chờ người có quyền phê duyệt; từ chối có thể áp dụng quy tắc phạt.",
                "PendingEndorsement", "Hôm nay",
                ["Phê duyệt nâng cấp", "Từ chối nâng cấp"])
        ],
        AdminWorkflowCreationMode.Skill,
        SkillCategories)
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
            "Duyệt đề xuất" => item with
            {
                Status = "Approved",
                Description = "Kỹ năng được Admin tạo/duyệt và có thể dùng trong danh mục.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Từ chối đề xuất" => item with
            {
                Status = "Rejected",
                Description = "Đề xuất bị loại khỏi danh mục theo quy trình.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Chấp nhận để kiểm tra" => item with
            {
                Status = "PendingVerification",
                Description = "Đã chuyển sang bước xác minh bằng bài kiểm tra; chưa thay đổi SkillProfile.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Bỏ qua yêu cầu" => item with
            {
                Status = "Rejected",
                Description = "Yêu cầu phản ánh bị từ chối; kỹ năng cá nhân không thay đổi.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Phê duyệt nâng cấp" => item with
            {
                Status = "Approved",
                Description = "Yêu cầu được duyệt; cập nhật cấp độ và ghi SkillHistoryEntry theo nghiệp vụ.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Từ chối nâng cấp" => item with
            {
                Status = "Rejected",
                Description = "Yêu cầu bị từ chối; quy tắc hạ cấp Endorsement được áp dụng theo nghiệp vụ.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            "Liên kết kỹ năng liên quan" => item with
            {
                Description = $"{item.Description} Liên kết mẫu: {supplement}.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            _ => throw new ArgumentOutOfRangeException(nameof(action), action,
                "Thao tác kỹ năng không được hỗ trợ.")
        };
    }

    protected override string? ValidateActionSupplement(
        AdminWorkflowItem item,
        string action,
        string supplement)
    {
        if (action != "Liên kết kỹ năng liên quan")
            return null;
        if (string.Equals(item.Title, supplement, StringComparison.OrdinalIgnoreCase))
            return "Không thể liên kết kỹ năng với chính nó.";
        return Items.Any(existing =>
                   existing.Category.StartsWith("Danh mục kỹ năng", StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(existing.Title, supplement, StringComparison.OrdinalIgnoreCase))
            ? null
            : "Chỉ có thể liên kết tới kỹ năng đã có trong danh mục mẫu.";
    }

    protected override bool TryCreateWorkflowItem(
        string name,
        string option,
        decimal? amount,
        string reason,
        out AdminWorkflowItem? item,
        out string error)
    {
        if (!SkillCategories.Contains(option, StringComparer.Ordinal))
        {
            item = null;
            error = "Danh mục kỹ năng không hợp lệ.";
            return false;
        }

        if (Items.Any(existing =>
                existing.Category.StartsWith("Danh mục kỹ năng", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.Title, name, StringComparison.OrdinalIgnoreCase)))
        {
            item = null;
            error = "Kỹ năng đã có trong danh mục mẫu.";
            return false;
        }

        item = new AdminWorkflowItem(
            $"SKILL-PREVIEW-{Guid.NewGuid():N}",
            name,
            $"Danh mục kỹ năng · {option}",
            "Admin tạo kỹ năng mới; được duyệt ngay theo nghiệp vụ.",
            "Approved",
            "Vừa tạo",
            ["Liên kết kỹ năng liên quan"],
            reason);
        error = string.Empty;
        return true;
    }
}
