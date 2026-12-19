using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

internal static class RecruitmentRules
{
    public static async Task<Account?> GetCurrentAccount(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var id = session.GetUserId();
        return !id.HasValue || id.Value == Guid.Empty
            ? null
            : await db.Accounts.SingleOrDefaultAsync(account => account.Id == id.Value, ct);
    }

    public static async Task<User?> GetCurrentUser(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        return account is User { IsVerified: true } user && user.Status == EntityStatus.Active ? user : null;
    }

    public static async Task<Admin?> GetSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        return account is Admin { IsVerified: true } admin && admin.Status == EntityStatus.Active ? admin : null;
    }

    public static async Task<Company?> GetOwnedCompany(
        IApplicationDbContext db, ICurrentSessionProvider session, Guid companyId, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        if (account is not AdminCompany adminCompany ||
            !adminCompany.IsVerified ||
            adminCompany.Status != EntityStatus.Active ||
            adminCompany.CompanyId != companyId)
            return null;
        return await db.Companies.SingleOrDefaultAsync(company =>
            company.Id == companyId && company.IsVerified && company.Status == EntityStatus.Active, ct);
    }

    public static async Task<Company?> GetRecruitingCompany(
        IApplicationDbContext db, ICurrentSessionProvider session, Guid companyId, CancellationToken ct)
    {
        var account = await GetCurrentAccount(db, session, ct);
        var hasAccess = account switch
        {
            AdminCompany admin => admin.IsVerified &&
                                 admin.Status == EntityStatus.Active &&
                                 admin.CompanyId == companyId,
            Staff staff => staff.IsVerified &&
                           staff.Status == EntityStatus.Active &&
                           staff.IsActive &&
                           staff.DepartmentRole == StaffDepartmentRole.HumanResources &&
                           staff.CanManageRecruitment &&
                           staff.CompanyId == companyId,
            _ => false
        };
        if (!hasAccess) return null;

        return await db.Companies.SingleOrDefaultAsync(company =>
            company.Id == companyId && company.IsVerified && company.Status == EntityStatus.Active, ct);
    }

    public static async Task<bool> IsCompanyAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, Guid companyId, CancellationToken ct) =>
        await GetOwnedCompany(db, session, companyId, ct) is not null;

    public static async Task<bool> SkillIdsExist(
        IApplicationDbContext db, IReadOnlyCollection<Guid>? skillIds, CancellationToken ct)
    {
        if (skillIds is null || skillIds.Count == 0) return true;
        var ids = skillIds.Distinct().ToArray();
        if (ids.Contains(Guid.Empty)) return false;
        return await db.Skills.CountAsync(skill =>
            ids.Contains(skill.Id) && skill.IsApproved && skill.Status == EntityStatus.Active, ct) == ids.Length;
    }

    public static bool TryPaging(int page, int pageSize, out int skip)
    {
        skip = 0;
        if (page < 1 || pageSize is < 1 or > 100) return false;
        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue) return false;
        skip = (int)offset;
        return true;
    }

    public static bool TryPostingStatus(string? value, out JobPostingStatus? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!Enum.TryParse(value.Trim(), true, out JobPostingStatus parsed) ||
            !Enum.IsDefined(parsed) ||
            !string.Equals(Enum.GetName(parsed), value.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        status = parsed;
        return true;
    }

    public static bool TryApplicationStatus(string? value, out ApplicationStatus? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!Enum.TryParse(value.Trim(), true, out ApplicationStatus parsed) ||
            !Enum.IsDefined(parsed) ||
            !string.Equals(Enum.GetName(parsed), value.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        status = parsed;
        return true;
    }

    public static bool IsUniqueViolation(DbUpdateException exception, params string[] constraints) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: not null
        } postgresException && constraints.Contains(postgresException.ConstraintName, StringComparer.Ordinal);

    public static async Task<bool> CanReview(
        IApplicationDbContext db,
        Account reviewer,
        ReviewTargetType targetType,
        Guid targetId,
        CancellationToken ct)
    {
        if (targetId == Guid.Empty || targetId == reviewer.Id) return false;
        switch (targetType)
        {
            case ReviewTargetType.Company:
                return reviewer is User &&
                       await db.Companies.AnyAsync(company =>
                           company.Id == targetId && company.IsVerified && company.Status == EntityStatus.Active, ct) &&
                       await (
                           from application in db.JobApplications
                           join posting in db.JobPostings on application.JobPostingId equals posting.Id
                           where application.UserId == reviewer.Id &&
                                 application.ApplicationStatus == ApplicationStatus.Accepted &&
                                 posting.CompanyId == targetId
                           select application.Id).AnyAsync(ct);
            case ReviewTargetType.User:
                if (reviewer is not AdminCompany companyAdmin ||
                    companyAdmin.Status != EntityStatus.Active ||
                    !await db.Companies.AnyAsync(company =>
                        company.Id == companyAdmin.CompanyId &&
                        company.IsVerified &&
                        company.Status == EntityStatus.Active, ct))
                    return false;
                return await db.Users.AnyAsync(user =>
                           user.Id == targetId && user.IsVerified && user.Status == EntityStatus.Active, ct) &&
                       await db.JobApplications.AnyAsync(application =>
                           application.UserId == targetId &&
                           application.ApplicationStatus == ApplicationStatus.Accepted &&
                           db.JobPostings.Any(posting =>
                               posting.Id == application.JobPostingId &&
                               posting.CompanyId == companyAdmin.CompanyId), ct);
            case ReviewTargetType.School:
                if (!await db.Schools.AnyAsync(school =>
                        school.Id == targetId && school.IsVerified && school.Status == EntityStatus.Active, ct))
                    return false;
                return reviewer switch
                {
                    Student student => student.SchoolId == targetId && student.IsActive,
                    Teacher teacher => teacher.SchoolId == targetId && teacher.IsActive,
                    _ => false
                };
            default:
                return false;
        }
    }
}
