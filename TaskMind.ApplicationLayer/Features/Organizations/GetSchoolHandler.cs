using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles the school retrieval workflow.</summary>
public sealed class GetSchoolHandler : IRequestHandler<GetSchoolQuery, ServiceResult<PublicOrganizationDto>>
{
    private readonly IApplicationDbContext _db;
    public GetSchoolHandler(IApplicationDbContext db) => _db = db;

    /// <summary>Retrieves data for the query to retrieve school.</summary>
    public async Task<ServiceResult<PublicOrganizationDto>> Handle(GetSchoolQuery query, CancellationToken ct)
    {
        var item = await _db.Schools.AsNoTracking().Where(school =>
                school.Id == query.SchoolId && school.IsVerified && school.Status == EntityStatus.Active)
            .Select(school => new PublicOrganizationDto(
                school.Id, school.SchoolName, school.Field, school.Email, school.Phone,
                new OrganizationAddressDto(school.Address.Street, school.Address.City, school.Address.Country),
                school.MembershipPackage))
            .SingleOrDefaultAsync(ct);
        return item is null
            ? ServiceResult<PublicOrganizationDto>.NotFound("Không tìm thấy cơ sở đào tạo.")
            : ServiceResult<PublicOrganizationDto>.Success(item);
    }
}
