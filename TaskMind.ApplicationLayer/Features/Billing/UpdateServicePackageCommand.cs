using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a command to update a service package.</summary>
public sealed record UpdateServicePackageCommand(Guid PackageId, UpdateServicePackageRequest Request)
    : IRequest<ServiceResult>;

/// <summary>Handles service package workflows.</summary>
public sealed partial class ServicePackageHandlers : IRequestHandler<UpdateServicePackageCommand, ServiceResult>
{
    /// <summary>Processes the request to update a service package.</summary>
    public async Task<ServiceResult> Handle(UpdateServicePackageCommand command, CancellationToken ct)
    {
        if (await OrganizationAdmin(ct) is null) return ServiceResult.Forbidden();
        if (!TryParse(command.Request.Scope, out ServicePackageScope scope) ||
            !TryParse(command.Request.BillingCycle, out ServiceBillingCycle cycle) ||
            command.Request.Price < 0 ||
            string.IsNullOrWhiteSpace(command.Request.Name))
            return ServiceResult.Failure("Phạm vi, chu kỳ hoặc giá gói dịch vụ không hợp lệ.");
        var package = await _db.ServicePackages
            .Include(item => item.Benefits)
            .SingleOrDefaultAsync(item => item.Id == command.PackageId, ct);
        if (package is null) return ServiceResult.NotFound("Không tìm thấy gói dịch vụ.");
        if (await _db.ServicePackages.AnyAsync(
                item => item.Id != package.Id &&
                        item.Name.ToLower() == command.Request.Name.Trim().ToLower(), ct))
            return ServiceResult.Failure("Tên gói dịch vụ đã được sử dụng.");

        var companies = await _db.Companies
            .Where(item => item.MembershipPackage == package.Name)
            .ToListAsync(ct);
        var schools = await _db.Schools
            .Where(item => item.MembershipPackage == package.Name)
            .ToListAsync(ct);
        if ((companies.Count > 0 && scope is not (ServicePackageScope.Company or ServicePackageScope.Both)) ||
            (schools.Count > 0 && scope is not (ServicePackageScope.School or ServicePackageScope.Both)))
            return ServiceResult.Failure("Không thể đổi phạm vi khi gói đang được tổ chức không tương thích sử dụng.");

        var result = package.UpdateDetails(
            command.Request.Name,
            scope,
            Money.Of(command.Request.Price),
            cycle,
            command.Request.Benefits);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        foreach (var benefit in package.Benefits)
            _db.Entry(benefit).State = EntityState.Added;
        foreach (var company in companies)
            company.ChangeMembershipPackage(package.Name);
        foreach (var school in schools)
            school.ChangeMembershipPackage(package.Name);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật gói dịch vụ.");
    }
}
