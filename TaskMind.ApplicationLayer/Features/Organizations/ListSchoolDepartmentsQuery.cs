using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListSchoolDepartmentsQuery(Guid SchoolId)
    : IRequest<ServiceResult<PageResult<SchoolDepartmentResult>>>;

public sealed class ListSchoolDepartmentsHandler
    : IRequestHandler<ListSchoolDepartmentsQuery, ServiceResult<PageResult<SchoolDepartmentResult>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListSchoolDepartmentsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<PageResult<SchoolDepartmentResult>>> Handle(
        ListSchoolDepartmentsQuery query, CancellationToken cancellationToken)
    {
        var actor = await OrganizationRules.GetCurrentAccount(_db, _session, cancellationToken);
        if (actor is not Admin && (actor is not AdminSchool schoolAdmin || schoolAdmin.SchoolId != query.SchoolId))
            return ServiceResult<PageResult<SchoolDepartmentResult>>.Forbidden();

        var departments = await _db.SchoolDepartments.AsNoTracking()
            .Where(item => item.SchoolId == query.SchoolId)
            .OrderBy(item => item.Name)
            .Select(item => new SchoolDepartmentResult(
                item.Id, item.SchoolId, item.Name, item.Description, item.Status.ToString()))
            .ToArrayAsync(cancellationToken);
        return ServiceResult<PageResult<SchoolDepartmentResult>>.Success(
            new PageResult<SchoolDepartmentResult>(departments, 1, departments.Length, departments.Length));
    }
}
