using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

internal static partial class OrganizationRules
{
    /// <summary>Retrieves current account.</summary>
    public static async Task<Account?> GetCurrentAccount(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var id = session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        return await db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
    }

    /// <summary>Retrieves current user.</summary>
    public static async Task<User?> GetCurrentUser(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        return account is User { IsVerified: true } user && user.Status == EntityStatus.Active ? user : null;
    }

    /// <summary>Retrieves system admin.</summary>
    public static async Task<Admin?> GetSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        return account is Admin { IsVerified: true } admin && admin.Status == EntityStatus.Active ? admin : null;
    }

    /// <summary>Performs the is system admin operation.</summary>
    public static async Task<bool> IsSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct) =>
        await GetSystemAdmin(db, session, ct) is not null;

    public static async Task<bool> CanManageCompanyStaff(
        IApplicationDbContext db, Account? account, Guid companyId, CancellationToken ct)
    {
        if (!await db.Companies.AnyAsync(item =>
                item.Id == companyId &&
                item.IsVerified &&
                item.Status == EntityStatus.Active, ct))
            return false;

        return account switch
        {
            AdminCompany admin =>
                admin.IsVerified && admin.Status == EntityStatus.Active &&
                admin.CompanyId == companyId,
            Staff staff =>
                staff.IsVerified && staff.Status == EntityStatus.Active &&
                staff.IsActive && staff.CompanyId == companyId &&
                staff.DepartmentRole == StaffDepartmentRole.HumanResources,
            _ => false
        };
    }

    public static async Task<bool> CanManageCompanyRecruitment(
        IApplicationDbContext db, Account? account, Guid companyId, CancellationToken ct)
    {
        if (!await db.Companies.AnyAsync(item =>
                item.Id == companyId &&
                item.IsVerified &&
                item.Status == EntityStatus.Active, ct))
            return false;

        return account switch
        {
            AdminCompany admin =>
                admin.IsVerified && admin.Status == EntityStatus.Active &&
                admin.CompanyId == companyId,
            Staff staff =>
                staff.IsVerified && staff.Status == EntityStatus.Active &&
                staff.IsActive && staff.CompanyId == companyId &&
                staff.DepartmentRole == StaffDepartmentRole.HumanResources &&
                staff.CanManageRecruitment,
            _ => false
        };
    }

    /// <summary>Performs the is valid email operation.</summary>
    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) &&
        System.Net.Mail.MailAddress.TryCreate(email, out var parsed) &&
        string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);

    /// <summary>Performs the is address valid operation.</summary>
    public static bool IsAddressValid(OrganizationAddressDto? address) =>
        address is not null &&
        !string.IsNullOrWhiteSpace(address.Street) &&
        !string.IsNullOrWhiteSpace(address.City) &&
        !string.IsNullOrWhiteSpace(address.Country);

    /// <summary>Performs the is unique violation operation.</summary>
    public static bool IsUniqueViolation(DbUpdateException exception, params string[] constraints) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: not null
        } postgresException && constraints.Contains(postgresException.ConstraintName, StringComparer.Ordinal);

    /// <summary>Performs the to address operation.</summary>
    public static Address ToAddress(OrganizationAddressDto? address) =>
        address is null ? new Address() : new Address(address.Street ?? "", address.City ?? "", address.Country ?? "");

    /// <summary>Attempts to paging.</summary>
    public static bool TryPaging(int page, int pageSize, out int skip)
    {
        skip = 0;
        if (page < 1 || pageSize is < 1 or > 100) return false;
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue) return false;
        skip = (int)offset;
        return true;
    }

    /// <summary>Attempts to status.</summary>
    public static bool TryStatus(string? value, out string? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (string.Equals(value, "Pending", StringComparison.OrdinalIgnoreCase))
            status = "Pending";
        else if (string.Equals(value, "Approved", StringComparison.OrdinalIgnoreCase))
            status = "Approved";
        else if (string.Equals(value, "Rejected", StringComparison.OrdinalIgnoreCase))
            status = "Rejected";
        else
            return false;
        return true;
    }

    }
