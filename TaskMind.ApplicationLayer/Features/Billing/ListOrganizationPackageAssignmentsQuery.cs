using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query to list organization package assignments.</summary>
public sealed record ListOrganizationPackageAssignmentsQuery
    : IRequest<ServiceResult<OrganizationPackageAssignmentListDto>>;

/// <summary>Handles service package workflows.</summary>
public sealed partial class ServicePackageHandlers : IRequestHandler<ListOrganizationPackageAssignmentsQuery, ServiceResult<OrganizationPackageAssignmentListDto>>
{
    /// <summary>Retrieves data for the query to list organization package assignments.</summary>
    public async Task<ServiceResult<OrganizationPackageAssignmentListDto>> Handle(
        ListOrganizationPackageAssignmentsQuery query,
        CancellationToken ct)
    {
        if (await OrganizationAdmin(ct) is null)
            return ServiceResult<OrganizationPackageAssignmentListDto>.Forbidden();
        var packages = await _db.ServicePackages.AsNoTracking().ToListAsync(ct);
        var packageCodesByName = packages
            .GroupBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().PackageCode,
                StringComparer.OrdinalIgnoreCase);
        var companies = await _db.Companies.AsNoTracking().ToListAsync(ct);
        var schools = await _db.Schools.AsNoTracking().ToListAsync(ct);
        var items = companies.Select(item => new OrganizationPackageAssignmentDto(
                item.Id,
                item.CompanyName,
                "Company",
                item.MembershipPackage,
                packageCodesByName.TryGetValue(item.MembershipPackage, out var companyCode)
                    ? companyCode
                    : null,
                item.Status.ToString()))
            .Concat(schools.Select(item => new OrganizationPackageAssignmentDto(
                item.Id,
                item.SchoolName,
                "School",
                item.MembershipPackage,
                packageCodesByName.TryGetValue(item.MembershipPackage, out var schoolCode)
                    ? schoolCode
                    : null,
                item.Status.ToString())))
            .OrderBy(item => item.OrganizationName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return ServiceResult<OrganizationPackageAssignmentListDto>.Success(
            new OrganizationPackageAssignmentListDto(items));
    }
}
