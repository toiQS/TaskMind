using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record AdminOrganizationPageDto(
    IReadOnlyCollection<OrganizationManagementResult> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record ListAdminOrganizationsQuery(
    string? Type,
    string? Status,
    int Page,
    int PageSize) : IRequest<ServiceResult<AdminOrganizationPageDto>>;

public sealed class ListAdminOrganizationsHandler
    : IRequestHandler<ListAdminOrganizationsQuery, ServiceResult<AdminOrganizationPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListAdminOrganizationsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminOrganizationPageDto>> Handle(
        ListAdminOrganizationsQuery query, CancellationToken ct)
    {
        if (!await OrganizationRules.IsSystemAdmin(_db, _session, ct))
            return ServiceResult<AdminOrganizationPageDto>.Forbidden();
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<AdminOrganizationPageDto>.Failure("Thông tin phân trang không hợp lệ.");

        var type = query.Type?.Trim();
        if (!string.IsNullOrEmpty(type) &&
            !string.Equals(type, "Company", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(type, "School", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<AdminOrganizationPageDto>.Failure("Type chỉ nhận Company hoặc School.");

        EntityStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<EntityStatus>(query.Status, true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
                return ServiceResult<AdminOrganizationPageDto>.Failure("Status không hợp lệ.");
            status = parsedStatus;
        }

        var organizations = new List<OrganizationManagementResult>();
        if (string.IsNullOrEmpty(type) || string.Equals(type, "Company", StringComparison.OrdinalIgnoreCase))
        {
            var companies = _db.Companies.AsNoTracking().AsQueryable();
            if (status.HasValue) companies = companies.Where(item => item.Status == status.Value);
            organizations.AddRange(await companies.Select(item => new OrganizationManagementResult(
                    item.Id, item.CompanyName, "Company", item.Status.ToString(),
                    new DateTimeOffset(DateTime.SpecifyKind(item.UpdateAt, DateTimeKind.Utc))))
                .ToListAsync(ct));
        }
        if (string.IsNullOrEmpty(type) || string.Equals(type, "School", StringComparison.OrdinalIgnoreCase))
        {
            var schools = _db.Schools.AsNoTracking().AsQueryable();
            if (status.HasValue) schools = schools.Where(item => item.Status == status.Value);
            organizations.AddRange(await schools.Select(item => new OrganizationManagementResult(
                    item.Id, item.SchoolName, "School", item.Status.ToString(),
                    new DateTimeOffset(DateTime.SpecifyKind(item.UpdateAt, DateTimeKind.Utc))))
                .ToListAsync(ct));
        }

        var ordered = organizations.OrderByDescending(item => item.UpdatedAt).ThenBy(item => item.Id).ToArray();
        var totalCount = ordered.Length;
        var items = ordered.Skip(skip).Take(query.PageSize).ToArray();
        return ServiceResult<AdminOrganizationPageDto>.Success(
            new AdminOrganizationPageDto(items, query.Page, query.PageSize, totalCount));
    }
}
