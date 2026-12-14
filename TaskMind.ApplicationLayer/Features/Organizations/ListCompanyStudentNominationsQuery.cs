using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query to list company student nominations.</summary>
public sealed record ListCompanyStudentNominationsQuery(Guid CompanyId)
    : IRequest<ServiceResult<StudentNominationListDto>>;

/// <summary>Handles student nomination workflows.</summary>
public sealed partial class StudentNominationHandlers : IRequestHandler<ListCompanyStudentNominationsQuery, ServiceResult<StudentNominationListDto>>
{
    /// <summary>Retrieves data for the query to list company student nominations.</summary>
    public async Task<ServiceResult<StudentNominationListDto>> Handle(
        ListCompanyStudentNominationsQuery query,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin || admin.CompanyId != query.CompanyId ||
            !await _db.Companies.AnyAsync(item =>
                item.Id == query.CompanyId && item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<StudentNominationListDto>.Forbidden();
        var nominations = await _db.StudentNominations.AsNoTracking()
            .Where(item => item.TargetCompanyId == query.CompanyId &&
                           item.WorkflowStatus != StudentNominationStatus.AwaitingSchoolReview)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(ct);
        return await ToNominationList(nominations, ct);
    }
}
