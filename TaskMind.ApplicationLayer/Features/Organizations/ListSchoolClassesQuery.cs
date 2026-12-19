using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListSchoolClassesQuery(Guid SchoolId, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ClassResult>>>;

public sealed class ListSchoolClassesHandler
    : IRequestHandler<ListSchoolClassesQuery, ServiceResult<PageResult<ClassResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListSchoolClassesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<PageResult<ClassResult>>> Handle(
        ListSchoolClassesQuery query, CancellationToken cancellationToken)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, cancellationToken);
        if (actor is not Admin && (actor is not AdminSchool schoolAdmin || schoolAdmin.SchoolId != query.SchoolId))
            return ServiceResult<PageResult<ClassResult>>.Forbidden();
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<PageResult<ClassResult>>.Failure("Thông tin phân trang không hợp lệ.");
        var classes = _db.SchoolClasses.AsNoTracking().Where(item => item.SchoolId == query.SchoolId);
        var total = await classes.CountAsync(cancellationToken);
        var rows = await classes.OrderBy(item => item.Name).Skip(skip).Take(query.PageSize)
            .Select(item => new ClassResult(item.Id, item.Name, item.Description, item.TeacherId,
                item.Members.Count, item.Status.ToString()))
            .ToArrayAsync(cancellationToken);
        return ServiceResult<PageResult<ClassResult>>.Success(
            new PageResult<ClassResult>(rows, query.Page, query.PageSize, total));
    }
}
