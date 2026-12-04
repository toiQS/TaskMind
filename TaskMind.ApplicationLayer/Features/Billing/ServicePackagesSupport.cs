using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed record ServicePackageDto(
    Guid Id,
    string PackageCode,
    string Name,
    string Scope,
    decimal Price,
    string Currency,
    string BillingCycle,
    IReadOnlyCollection<string> Benefits,
    bool IsActive);

public sealed record ServicePackageListDto(IReadOnlyCollection<ServicePackageDto> Items);

public sealed record OrganizationPackageAssignmentDto(
    Guid OrganizationId,
    string OrganizationName,
    string OrganizationType,
    string MembershipPackage,
    string? PackageCode,
    string Status);

public sealed record OrganizationPackageAssignmentListDto(
    IReadOnlyCollection<OrganizationPackageAssignmentDto> Items);

public sealed record CreateServicePackageRequest(
    string PackageCode,
    string Name,
    string Scope,
    decimal Price,
    string BillingCycle,
    IReadOnlyCollection<string>? Benefits);

public sealed record UpdateServicePackageRequest(
    string Name,
    string Scope,
    decimal Price,
    string BillingCycle,
    IReadOnlyCollection<string>? Benefits);

public sealed record SetServicePackageActiveRequest(bool IsActive);

public sealed partial class ServicePackageHandlers
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ServicePackageHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }











    private async Task<Admin?> OrganizationAdmin(CancellationToken ct)
    {
        var id = _session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is Admin { IsVerified: true, Status: EntityStatus.Active } admin ? admin : null;
    }

    private static bool TryParse<TEnum>(string? value, out TEnum result)
        where TEnum : struct, Enum =>
        Enum.TryParse(value, true, out result) &&
        Enum.IsDefined(result) &&
        string.Equals(Enum.GetName(result), value?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static ServicePackageDto ToDto(ServicePackage item) => new(
        item.Id,
        item.PackageCode,
        item.Name,
        item.Scope.ToString(),
        item.Price.Amount,
        item.Price.Currency,
        item.BillingCycle.ToString(),
        item.Benefits.Select(benefit => benefit.Description).ToArray(),
        item.IsActive);
}
