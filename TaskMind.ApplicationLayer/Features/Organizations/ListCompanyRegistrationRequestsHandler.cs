using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the company registration requests listing workflow.</summary>
public sealed class ListCompanyRegistrationRequestsHandler
    : IRequestHandler<ListCompanyRegistrationRequestsQuery, ServiceResult<OrganizationRegistrationPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListCompanyRegistrationRequestsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list company registration requests.</summary>
    public async Task<ServiceResult<OrganizationRegistrationPageDto>> Handle(
        ListCompanyRegistrationRequestsQuery query, CancellationToken ct)
    {
        if (!await OrganizationRules.IsSystemAdmin(_db, _session, ct))
            return ServiceResult<OrganizationRegistrationPageDto>.Forbidden();
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<OrganizationRegistrationPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!OrganizationRules.TryStatus(query.Status, out var status))
            return ServiceResult<OrganizationRegistrationPageDto>.Failure("Status chỉ nhận Pending, Approved hoặc Rejected.");

        var companies = _db.Companies.AsNoTracking().AsQueryable();
        if (status == "Pending")
            companies = companies.Where(item => !item.IsVerified && item.Status == EntityStatus.Paused);
        else if (status == "Approved")
            companies = companies.Where(item => item.IsVerified);
        else if (status == "Rejected")
            companies = companies.Where(item => item.Status == EntityStatus.Deleted);
        var total = await companies.CountAsync(ct);
        var items = await companies.OrderByDescending(item => item.JoinDate).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .Select(item => new OrganizationRegistrationItemDto(
                item.Id, item.CompanyName, item.Field, item.TaxCode, item.Email, item.Phone,
                new OrganizationAddressDto(item.Address.Street, item.Address.City, item.Address.Country),
                item.IsVerified ? "Approved" : item.Status == EntityStatus.Deleted ? "Rejected" : "Pending",
                item.JoinDate, item.RequestedByUserId))
            .ToListAsync(ct);
        return ServiceResult<OrganizationRegistrationPageDto>.Success(
            new OrganizationRegistrationPageDto(items, query.Page, query.PageSize, total));
    }
}
