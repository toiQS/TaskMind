using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query to list service packages.</summary>
public sealed record ListServicePackagesQuery(bool IncludeInactive = true)
    : IRequest<ServiceResult<ServicePackageListDto>>;

/// <summary>Handles service package workflows.</summary>
public sealed partial class ServicePackageHandlers : IRequestHandler<ListServicePackagesQuery, ServiceResult<ServicePackageListDto>>
{
    /// <summary>Retrieves data for the query to list service packages.</summary>
    public async Task<ServiceResult<ServicePackageListDto>> Handle(
        ListServicePackagesQuery query,
        CancellationToken ct)
    {
        if (await OrganizationAdmin(ct) is null)
            return ServiceResult<ServicePackageListDto>.Forbidden();
        var packages = await _db.ServicePackages.AsNoTracking()
            .Include(item => item.Benefits)
            .Where(item => query.IncludeInactive || item.IsActive)
            .OrderBy(item => item.PackageCode)
            .ToListAsync(ct);
        return ServiceResult<ServicePackageListDto>.Success(
            new ServicePackageListDto(packages.Select(ToDto).ToArray()));
    }
}
