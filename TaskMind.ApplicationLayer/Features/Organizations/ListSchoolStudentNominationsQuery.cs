using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListSchoolStudentNominationsQuery(Guid SchoolId)
    : IRequest<ServiceResult<StudentNominationListDto>>;

public sealed partial class StudentNominationHandlers : IRequestHandler<ListSchoolStudentNominationsQuery, ServiceResult<StudentNominationListDto>>
{
    public async Task<ServiceResult<StudentNominationListDto>> Handle(
        ListSchoolStudentNominationsQuery query,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (!await CanManageSchool(actor, query.SchoolId, ct))
            return ServiceResult<StudentNominationListDto>.Forbidden();
        var nominationQuery = _db.StudentNominations.AsNoTracking()
            .Where(item => item.SchoolId == query.SchoolId);
        if (actor is Teacher teacher)
            nominationQuery = nominationQuery.Where(item => item.TeacherId == teacher.Id);
        var nominations = await nominationQuery
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(ct);
        return await ToNominationList(nominations, ct);
    }
}
