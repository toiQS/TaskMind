using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminRecruitmentModerationViewModel : AdminWorkflowViewModel
{
    public AdminRecruitmentModerationViewModel() : base(
        "Kiểm duyệt tuyển dụng",
        "Hủy tin tuyển dụng vi phạm; ghi lý do và thông báo cho công ty theo nghiệp vụ.",
        Array.Empty<AdminWorkflowItem>())
    {
        SetDataNotice("API có GET /job-postings cho tin đang mở và POST /admin/job-postings/{id}/cancel, nhưng không có danh sách/hàng đợi tin được báo cáo dành cho Admin. Không hiển thị tin công khai như hàng đợi kiểm duyệt.");
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
        => throw new InvalidOperationException("Thao tác tuyển dụng phải được lưu qua API.");

    protected override async Task<AdminWorkflowItem> ApplyWorkflowActionAsync(
        AdminWorkflowItem item, string action, string reason, string supplement)
    {
        if (action != "Hủy tin vi phạm")
            throw new InvalidOperationException("Thao tác tuyển dụng không được hỗ trợ.");
        await AdminApiSupport.PostDataAsync<AdminApiSupport.OperationResult>(
            $"admin/job-postings/{item.Id}/cancel",
            new { Decision = "Cancel", Reason = reason });
        return item with { Status = "Cancelled", AvailableActions = Array.Empty<string>(), LastActionReason = reason };
    }

    protected override Task RefreshItemsAfterActionAsync() => LoadJobsAsync();

    private Task LoadJobsAsync() => Task.CompletedTask;
}
