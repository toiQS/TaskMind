using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record ListAdminCategoriesQuery : IRequest<ServiceResult<PageResult<AdminCategoryResult>>>;

public sealed class ListAdminCategoriesHandler
    : IRequestHandler<ListAdminCategoriesQuery, ServiceResult<PageResult<AdminCategoryResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListAdminCategoriesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<PageResult<AdminCategoryResult>>> Handle(
        ListAdminCategoriesQuery query, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<PageResult<AdminCategoryResult>>.Unauthorized();
        if (!await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<PageResult<AdminCategoryResult>>.Forbidden();
        var rows = await _db.AdminCategories.AsNoTracking().OrderBy(item => item.Name)
            .Select(item => new AdminCategoryResult(item.Id, item.Name, item.Description, item.Status.ToString()))
            .ToArrayAsync(cancellationToken);
        return ServiceResult<PageResult<AdminCategoryResult>>.Success(
            new PageResult<AdminCategoryResult>(rows, 1, rows.Length, rows.Length));
    }
}
