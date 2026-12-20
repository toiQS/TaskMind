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
        Array.Empty<AdminWorkflowItem>(),
        AdminWorkflowCreationMode.Skill,
        SkillCategories)
    {
        _ = LoadSkillsAsync();
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
        => throw new InvalidOperationException("Thao tác kỹ năng phải được lưu qua API.");

    protected override async Task<AdminWorkflowItem> ApplyWorkflowActionAsync(
        AdminWorkflowItem item, string action, string reason, string supplement)
    {
        var route = action switch
        {
            "Duyệt đề xuất" => $"admin/skill-proposals/{item.Id}/approve",
            "Từ chối đề xuất" => $"admin/skill-proposals/{item.Id}/reject",
            _ => throw new InvalidOperationException("API hiện không hỗ trợ thao tác kỹ năng này.")
        };
        object? body = action == "Từ chối đề xuất" ? new { Reason = reason } : null;
        await AdminApiSupport.PostDataAsync<AdminApiSupport.OperationResult>(route, body);
        return item with
        {
            Status = action == "Duyệt đề xuất" ? "Approved" : "Rejected",
            AvailableActions = Array.Empty<string>(),
            LastActionReason = reason
        };
    }

    protected override async Task<AdminWorkflowItem?> PersistCreatedItemAsync(
        AdminWorkflowItem proposedItem, string reason)
    {
        var skill = await AdminApiSupport.PostDataAsync<AdminApiSupport.SkillDto>(
            "admin/skills", new { Name = proposedItem.Title, Description = reason, Category = SelectedCreateOption });
        SetDataNotice($"Đã tạo kỹ năng {skill.Name} qua API.");
        return ToSkillItem(skill);
    }

    protected override Task RefreshItemsAfterActionAsync() => LoadSkillsAsync();

    private async Task LoadSkillsAsync()
    {
        try
        {
            var proposalsTask = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.SkillDto>>(
                "admin/skill-proposals?page=1&pageSize=100");
            var skillsTask = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.SkillDto>>(
                "skills?page=1&pageSize=100");
            await Task.WhenAll(proposalsTask, skillsTask);
            var items = proposalsTask.Result.Items
                .Select(proposal => new AdminWorkflowItem(
                    proposal.Id, proposal.Name, $"Proposal · {proposal.Category}",
                    $"Trạng thái đề xuất: {proposal.Level}", proposal.Level, string.Empty,
                    proposal.Level.Equals("Pending", StringComparison.OrdinalIgnoreCase)
                        ? ["Duyệt đề xuất", "Từ chối đề xuất"]
                        : Array.Empty<string>()))
                .Concat(skillsTask.Result.Items.Select(ToSkillItem))
                .ToArray();
            ReplaceItems(items);
            SetDataNotice($"Đã tải {proposalsTask.Result.Items.Count} đề xuất và {skillsTask.Result.Items.Count} kỹ năng từ API. Yêu cầu cấp độ/đánh giá không có API danh sách Admin.");
        }
        catch (Exception exception)
        {
            ReplaceItems(Array.Empty<AdminWorkflowItem>());
            SetDataNotice($"Không thể tải kỹ năng từ API: {exception.Message}");
        }
    }

    private static AdminWorkflowItem ToSkillItem(AdminApiSupport.SkillDto skill) =>
        new(skill.Id, skill.Name, $"Catalog · {skill.Category}",
            "Kỹ năng trong danh mục đã duyệt.", "Approved", string.Empty, Array.Empty<string>());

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
                   existing.Category.StartsWith("Catalog ·", StringComparison.OrdinalIgnoreCase) &&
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
                existing.Category.StartsWith("Catalog ·", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.Title, name, StringComparison.OrdinalIgnoreCase)))
        {
            item = null;
            error = "Kỹ năng đã có trong danh mục mẫu.";
            return false;
        }

        item = new AdminWorkflowItem(
            Guid.Empty,
            name,
            $"Catalog · {option}",
            "Đang gửi yêu cầu tạo kỹ năng lên API.",
            "Pending",
            string.Empty,
            Array.Empty<string>());
        error = string.Empty;
        return true;
    }
}
