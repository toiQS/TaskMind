using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record AdminAccountPageDto(
    IReadOnlyCollection<AdminAccountResult> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record ListAdminAccountsQuery(
    string? Role,
    string? Status,
    string? Search,
    int Page,
    int PageSize) : IRequest<ServiceResult<AdminAccountPageDto>>;

public sealed class ListAdminAccountsHandler
    : IRequestHandler<ListAdminAccountsQuery, ServiceResult<AdminAccountPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListAdminAccountsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminAccountPageDto>> Handle(
        ListAdminAccountsQuery query, CancellationToken ct)
    {
        if (!await OrganizationRules.IsSystemAdmin(_db, _session, ct))
            return ServiceResult<AdminAccountPageDto>.Forbidden();
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<AdminAccountPageDto>.Failure("Thông tin phân trang không hợp lệ.");

        AccountRole? role = null;
        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            if (!Enum.TryParse<AccountRole>(query.Role, true, out var parsedRole) || !Enum.IsDefined(parsedRole))
                return ServiceResult<AdminAccountPageDto>.Failure("Role không hợp lệ.");
            role = parsedRole;
        }
        EntityStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<EntityStatus>(query.Status, true, out var parsedStatus) || !Enum.IsDefined(parsedStatus))
                return ServiceResult<AdminAccountPageDto>.Failure("Status chỉ nhận Active, Paused, Blocked hoặc Deleted.");
            status = parsedStatus;
        }

        var accounts = new List<Account>();
        accounts.AddRange(await LoadAccounts(_db.Admins, ct));
        accounts.AddRange(await LoadAccounts(_db.AdminCompanies, ct));
        accounts.AddRange(await LoadAccounts(_db.AdminSchools, ct));
        accounts.AddRange(await LoadAccounts(_db.Staffs, ct));
        accounts.AddRange(await LoadAccounts(_db.Teachers, ct));
        accounts.AddRange(await LoadAccounts(_db.Students, ct));
        accounts.AddRange(await LoadAccounts(_db.Users, ct));

        IEnumerable<Account> filtered = accounts;
        if (role.HasValue) filtered = filtered.Where(account => account.Role == role.Value);
        if (status.HasValue) filtered = filtered.Where(account => account.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            filtered = filtered.Where(account =>
                account.Id.ToString().Contains(search, StringComparison.OrdinalIgnoreCase) ||
                account.Profile.Email.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                $"{account.Profile.FirstName} {account.Profile.LastName}"
                    .Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered.OrderBy(account => account.Profile.Email, StringComparer.OrdinalIgnoreCase)
            .ThenBy(account => account.Id).ToArray();
        var totalCount = ordered.Length;
        var items = ordered.Skip(skip).Take(query.PageSize).Select(account => new AdminAccountResult(
            account.Id,
            account.Profile.Email,
            $"{account.Profile.FirstName} {account.Profile.LastName}".Trim(),
            account.Role.ToString(),
            account.Status.ToString())).ToArray();
        return ServiceResult<AdminAccountPageDto>.Success(
            new AdminAccountPageDto(items, query.Page, query.PageSize, totalCount));
    }

    private static async Task<IReadOnlyCollection<TAccount>> LoadAccounts<TAccount>(
        DbSet<TAccount> accounts, CancellationToken ct)
        where TAccount : Account =>
        await accounts.AsNoTracking().Include(account => account.Profile).ToArrayAsync(ct);
}
