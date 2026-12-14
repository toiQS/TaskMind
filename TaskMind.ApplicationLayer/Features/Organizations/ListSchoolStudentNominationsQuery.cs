using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query to list school student nominations.</summary>
public sealed record ListSchoolStudentNominationsQuery(Guid SchoolId)
    : IRequest<ServiceResult<StudentNominationListDto>>;

/// <summary>Handles student nomination workflows.</summary>
public sealed partial class StudentNominationHandlers : IRequestHandler<ListSchoolStudentNominationsQuery, ServiceResult<StudentNominationListDto>>
{
    /// <summary>Retrieves data for the query to list school student nominations.</summary>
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
