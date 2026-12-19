using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;
using TaskMind.ApplicationLayer.Features.Organizations;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record ListAdminWorkflowsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<WorkflowResult>>>;

public sealed class ListAdminWorkflowsHandler
    : IRequestHandler<ListAdminWorkflowsQuery, ServiceResult<PageResult<WorkflowResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListAdminWorkflowsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<PageResult<WorkflowResult>>> Handle(
        ListAdminWorkflowsQuery query, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<PageResult<WorkflowResult>>.Unauthorized();
        if (!await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<PageResult<WorkflowResult>>.Forbidden();
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<PageResult<WorkflowResult>>.Failure("Thông tin phân trang không hợp lệ.");
        AdminWorkflowStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<AdminWorkflowStatus>(query.Status, true, out var parsed) || !Enum.IsDefined(parsed))
                return ServiceResult<PageResult<WorkflowResult>>.Failure("Trạng thái quy trình không hợp lệ.");
            status = parsed;
        }
        var workflows = _db.AdminWorkflows.AsNoTracking().Where(item => item.OwnerAccountId == accountId.Value);
        if (status.HasValue)
            workflows = workflows.Where(item => item.Status == status.Value);
        var total = await workflows.CountAsync(cancellationToken);
        var rows = await workflows.OrderBy(item => item.DueAtUtc).Skip(skip).Take(query.PageSize)
            .Select(item => new WorkflowResult(item.Id, item.Name, item.Category, item.Status.ToString(), item.DueAtUtc))
            .ToArrayAsync(cancellationToken);
        return ServiceResult<PageResult<WorkflowResult>>.Success(
            new PageResult<WorkflowResult>(rows, query.Page, query.PageSize, total));
    }
}
