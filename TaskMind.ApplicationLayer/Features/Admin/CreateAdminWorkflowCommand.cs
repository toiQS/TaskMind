using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record CreateAdminWorkflowCommand(WorkflowRequest Request)
    : IRequest<ServiceResult<WorkflowResult>>;

public sealed class CreateAdminWorkflowHandler
    : IRequestHandler<CreateAdminWorkflowCommand, ServiceResult<WorkflowResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateAdminWorkflowHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<WorkflowResult>> Handle(
        CreateAdminWorkflowCommand command, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<WorkflowResult>.Unauthorized();
        if (!await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<WorkflowResult>.Forbidden();
        var created = AdminWorkflow.Create(accountId.Value, command.Request.Title, command.Request.Category,
            command.Request.Description, command.Request.DueAt);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<WorkflowResult>.Failure(created.Message);
        _db.AdminWorkflows.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<WorkflowResult>.Success(new WorkflowResult(
            created.Data.Id, created.Data.Name, created.Data.Category, created.Data.Status.ToString(),
            created.Data.DueAtUtc), "Đã tạo quy trình quản trị.");
    }
}
