using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a command to create a service package.</summary>
public sealed record CreateServicePackageCommand(CreateServicePackageRequest Request)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles service package workflows.</summary>
public sealed partial class ServicePackageHandlers : IRequestHandler<CreateServicePackageCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to create a service package.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateServicePackageCommand command, CancellationToken ct)
    {
        if (await OrganizationAdmin(ct) is null)
            return ServiceResult<Guid>.Forbidden();
        if (!TryParse(command.Request.Scope, out ServicePackageScope scope) ||
            !TryParse(command.Request.BillingCycle, out ServiceBillingCycle cycle) ||
            command.Request.Price < 0 ||
            string.IsNullOrWhiteSpace(command.Request.Name))
            return ServiceResult<Guid>.Failure("Phạm vi, chu kỳ hoặc giá gói dịch vụ không hợp lệ.");
        var packageCode = command.Request.PackageCode?.Trim();
        if (string.IsNullOrWhiteSpace(packageCode) ||
            await _db.ServicePackages.AnyAsync(item => item.PackageCode == packageCode, ct))
            return ServiceResult<Guid>.Failure("Mã gói dịch vụ không hợp lệ hoặc đã tồn tại.");
        if (await _db.ServicePackages.AnyAsync(
                item => item.Name.ToLower() == command.Request.Name.Trim().ToLower(), ct))
            return ServiceResult<Guid>.Failure("Tên gói dịch vụ đã được sử dụng.");

        var result = ServicePackage.Create(
            packageCode,
            command.Request.Name,
            scope,
            Money.Of(command.Request.Price),
            cycle,
            command.Request.Benefits);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.ServicePackages.Add(result.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã tạo gói dịch vụ.");
    }
}
