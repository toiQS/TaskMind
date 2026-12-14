using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the school registration requests listing workflow.</summary>
public sealed class ListSchoolRegistrationRequestsHandler
    : IRequestHandler<ListSchoolRegistrationRequestsQuery, ServiceResult<OrganizationRegistrationPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListSchoolRegistrationRequestsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list school registration requests.</summary>
    public async Task<ServiceResult<OrganizationRegistrationPageDto>> Handle(
        ListSchoolRegistrationRequestsQuery query, CancellationToken ct)
    {
        if (!await OrganizationRules.IsSystemAdmin(_db, _session, ct))
            return ServiceResult<OrganizationRegistrationPageDto>.Forbidden();
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<OrganizationRegistrationPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!OrganizationRules.TryStatus(query.Status, out var status))
            return ServiceResult<OrganizationRegistrationPageDto>.Failure("Status chỉ nhận Pending, Approved hoặc Rejected.");

        var schools = _db.Schools.AsNoTracking().AsQueryable();
        if (status == "Pending")
            schools = schools.Where(item => !item.IsVerified && item.Status == EntityStatus.Paused);
        else if (status == "Approved")
            schools = schools.Where(item => item.IsVerified);
        else if (status == "Rejected")
            schools = schools.Where(item => item.Status == EntityStatus.Deleted);
        var total = await schools.CountAsync(ct);
        var items = await schools.OrderByDescending(item => item.JoinDate).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .Select(item => new OrganizationRegistrationItemDto(
                item.Id, item.SchoolName, item.Field, null, item.Email, item.Phone,
                new OrganizationAddressDto(item.Address.Street, item.Address.City, item.Address.Country),
                item.IsVerified ? "Approved" : item.Status == EntityStatus.Deleted ? "Rejected" : "Pending",
                item.JoinDate, item.RequestedByUserId))
            .ToListAsync(ct);
        return ServiceResult<OrganizationRegistrationPageDto>.Success(
            new OrganizationRegistrationPageDto(items, query.Page, query.PageSize, total));
    }
}
