using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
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
public sealed record ListServicePackagesQuery(bool IncludeInactive = true)
    : IRequest<ServiceResult<ServicePackageListDto>>;
public sealed record ListOrganizationPackageAssignmentsQuery
    : IRequest<ServiceResult<OrganizationPackageAssignmentListDto>>;
public sealed record CreateServicePackageCommand(CreateServicePackageRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record UpdateServicePackageCommand(Guid PackageId, UpdateServicePackageRequest Request)
    : IRequest<ServiceResult>;
public sealed record SetServicePackageActiveCommand(Guid PackageId, bool IsActive)
    : IRequest<ServiceResult>;

public sealed class ServicePackageHandlers :
    IRequestHandler<ListServicePackagesQuery, ServiceResult<ServicePackageListDto>>,
    IRequestHandler<ListOrganizationPackageAssignmentsQuery, ServiceResult<OrganizationPackageAssignmentListDto>>,
    IRequestHandler<CreateServicePackageCommand, ServiceResult<Guid>>,
    IRequestHandler<UpdateServicePackageCommand, ServiceResult>,
    IRequestHandler<SetServicePackageActiveCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ServicePackageHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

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
