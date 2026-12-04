using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record SetServicePackageActiveCommand(Guid PackageId, bool IsActive)
    : IRequest<ServiceResult>;

public sealed partial class ServicePackageHandlers : IRequestHandler<SetServicePackageActiveCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(SetServicePackageActiveCommand command, CancellationToken ct)
    {
        if (await OrganizationAdmin(ct) is null) return ServiceResult.Forbidden();
        var package = await _db.ServicePackages.SingleOrDefaultAsync(
            item => item.Id == command.PackageId, ct);
        if (package is null) return ServiceResult.NotFound("Không tìm thấy gói dịch vụ.");
        package.SetActive(command.IsActive);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.IsActive
            ? "Đã kích hoạt gói dịch vụ."
            : "Đã ngừng kinh doanh gói dịch vụ.");
    }
}
