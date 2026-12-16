using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

internal static class ChatRules
{
    /// <summary>Returns the current account only when it is verified and active.</summary>
    public static async Task<Account?> GetActiveAccount(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var id = session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    /// <summary>Returns the current account as a system administrator when applicable.</summary>
    public static async Task<Admin?> GetSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var account = await GetActiveAccount(db, session, ct);
        return account as Admin;
    }

    /// <summary>Checks that every supplied account identifier belongs to an active account.</summary>
    public static async Task<bool> AreActiveAccounts(
        IApplicationDbContext db, IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0 || ids.Contains(Guid.Empty)) return false;
        return await db.Accounts.CountAsync(account =>
            ids.Contains(account.Id) && account.IsVerified && account.Status == EntityStatus.Active, ct) == ids.Count;
    }

    /// <summary>Checks that all accounts are active members of the same communication scope.</summary>
    public static async Task<bool> AreCompatibleMembers(
        IApplicationDbContext db, IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var memberIds = ids.Distinct().ToArray();
        if (memberIds.Length < 2 || memberIds.Contains(Guid.Empty))
            return false;
        var accounts = await db.Accounts.AsNoTracking()
            .Where(item => memberIds.Contains(item.Id))
            .ToListAsync(ct);
        if (accounts.Count != memberIds.Length ||
            accounts.Any(item => !item.IsVerified || item.Status != EntityStatus.Active))
            return false;

        var scopes = new List<(int Type, Guid OrganizationId)>(accounts.Count);
        foreach (var account in accounts)
        {
            switch (account)
            {
                case User:
                    scopes.Add((0, Guid.Empty));
                    break;
                case AdminCompany adminCompany:
                    scopes.Add((1, adminCompany.CompanyId));
                    break;
                case Staff staff when staff.IsActive:
                    scopes.Add((1, staff.CompanyId));
                    break;
                case AdminSchool adminSchool:
                    scopes.Add((2, adminSchool.SchoolId));
                    break;
                case Teacher teacher when teacher.IsActive:
                    scopes.Add((2, teacher.SchoolId));
                    break;
                case Student student when student.IsActive:
                    scopes.Add((2, student.SchoolId));
                    break;
                default:
                    return false;
            }
        }

        var companyIds = scopes.Where(item => item.Type == 1)
            .Select(item => item.OrganizationId).Distinct().ToArray();
        var schoolIds = scopes.Where(item => item.Type == 2)
            .Select(item => item.OrganizationId).Distinct().ToArray();
        var activeCompanyIds = companyIds.Length == 0
            ? new HashSet<Guid>()
            : await db.Companies.AsNoTracking()
                .Where(item => companyIds.Contains(item.Id) &&
                               item.IsVerified && item.Status == EntityStatus.Active)
                .Select(item => item.Id).ToHashSetAsync(ct);
        var activeSchoolIds = schoolIds.Length == 0
            ? new HashSet<Guid>()
            : await db.Schools.AsNoTracking()
                .Where(item => schoolIds.Contains(item.Id) &&
                               item.IsVerified && item.Status == EntityStatus.Active)
                .Select(item => item.Id).ToHashSetAsync(ct);
        if (companyIds.Any(id => !activeCompanyIds.Contains(id)) ||
            schoolIds.Any(id => !activeSchoolIds.Contains(id)))
            return false;

        return scopes.All(item => item == scopes[0]);
    }

    /// <summary>Validates paging limits and computes the row offset.</summary>
    public static bool TryPaging(int page, int pageSize, out int skip)
    {
        skip = 0;
        if (page < 1 || pageSize is < 1 or > 100) return false;
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue) return false;
        skip = (int)offset;
        return true;
    }
}
