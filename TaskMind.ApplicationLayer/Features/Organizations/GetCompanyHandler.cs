using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the company retrieval workflow.</summary>
public sealed class GetCompanyHandler : IRequestHandler<GetCompanyQuery, ServiceResult<PublicOrganizationDto>>
{
    private readonly IApplicationDbContext _db;
    public GetCompanyHandler(IApplicationDbContext db) => _db = db;

    /// <summary>Retrieves data for the query to retrieve company.</summary>
    public async Task<ServiceResult<PublicOrganizationDto>> Handle(GetCompanyQuery query, CancellationToken ct)
    {
        var item = await _db.Companies.AsNoTracking().Where(company =>
                company.Id == query.CompanyId && company.IsVerified && company.Status == EntityStatus.Active)
            .Select(company => new PublicOrganizationDto(
                company.Id, company.CompanyName, company.Field, company.Email, company.Phone,
                new OrganizationAddressDto(company.Address.Street, company.Address.City, company.Address.Country),
                company.MembershipPackage))
            .SingleOrDefaultAsync(ct);
        return item is null
            ? ServiceResult<PublicOrganizationDto>.NotFound("Không tìm thấy công ty.")
            : ServiceResult<PublicOrganizationDto>.Success(item);
    }
}
