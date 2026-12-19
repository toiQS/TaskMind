using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(Category), nameof(Status), nameof(DueAtUtc))]
public sealed class AdminWorkflow : AggregateRoot
{
    public Guid OwnerAccountId { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public AdminWorkflowStatus Status { get; private set; } = AdminWorkflowStatus.Pending;
    public string? ActionReason { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }

    private AdminWorkflow() { }

    public static Result<AdminWorkflow> Create(
        Guid ownerAccountId,
        string title,
        string category,
        string? description,
        DateTimeOffset? dueAtUtc)
    {
        if (ownerAccountId == Guid.Empty)
            return Result<AdminWorkflow>.Failure("OwnerAccountId không hợp lệ.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
            return Result<AdminWorkflow>.Failure("Tên quy trình không hợp lệ.");
        if (string.IsNullOrWhiteSpace(category) || category.Trim().Length > 100)
            return Result<AdminWorkflow>.Failure("Nhóm quy trình không hợp lệ.");

        var workflow = new AdminWorkflow
        {
            OwnerAccountId = ownerAccountId,
            Category = category.Trim(),
            Description = description?.Trim() ?? string.Empty,
            DueAtUtc = dueAtUtc,
            Status = AdminWorkflowStatus.Pending
        };
        workflow.SetName(title.Trim());
        return Result<AdminWorkflow>.Success(workflow);
    }

    public Result Process(AdminWorkflowStatus status, string reason)
    {
        if (status is not (AdminWorkflowStatus.Completed or AdminWorkflowStatus.Cancelled))
            return Result.Failure("Trạng thái xử lý quy trình không hợp lệ.");
        if (Status is AdminWorkflowStatus.Completed or AdminWorkflowStatus.Cancelled)
            return Result.Failure("Quy trình đã được xử lý.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            return Result.Failure("Lý do xử lý không hợp lệ.");
        Status = status;
        ActionReason = reason.Trim();
        return Result.Success();
    }
}
