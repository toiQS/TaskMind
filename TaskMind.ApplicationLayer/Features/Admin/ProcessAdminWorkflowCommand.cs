using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record ProcessAdminWorkflowCommand(Guid WorkflowId, AdminWorkflowStatus Status, string Reason)
    : IRequest<ServiceResult<WorkflowResult>>;

public sealed class ProcessAdminWorkflowHandler
    : IRequestHandler<ProcessAdminWorkflowCommand, ServiceResult<WorkflowResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ProcessAdminWorkflowHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<WorkflowResult>> Handle(
        ProcessAdminWorkflowCommand command, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<WorkflowResult>.Unauthorized();
        if (!await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<WorkflowResult>.Forbidden();
        var workflow = await _db.AdminWorkflows.SingleOrDefaultAsync(
            item => item.Id == command.WorkflowId, cancellationToken);
        if (workflow is null)
            return ServiceResult<WorkflowResult>.NotFound("Không tìm thấy quy trình.");
        var processed = workflow.Process(command.Status, command.Reason);
        if (!processed.IsSuccess)
            return ServiceResult<WorkflowResult>.Failure(processed.Message);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<WorkflowResult>.Success(new WorkflowResult(
            workflow.Id, workflow.Name, workflow.Category, workflow.Status.ToString(), workflow.DueAtUtc),
            "Đã cập nhật trạng thái quy trình.");
    }
}
