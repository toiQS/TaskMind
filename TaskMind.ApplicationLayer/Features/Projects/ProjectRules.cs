using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

internal static class ProjectRules
{
    /// <summary>Maps the source entity to its application response model.</summary>
    public static ProjectDto ToDto(Project project) => new(
        project.Id,
        project.Title,
        project.Description,
        project.SourceType.ToString(),
        project.OwningEntityId,
        project.IsExchangeProject,
        project.ProjectStatus.ToString(),
        project.Members.Count(member => member.IsActive),
        project.CreateAt);

    /// <summary>Retrieves active account.</summary>
    public static async Task<Account?> GetActiveAccount(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var id = session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    /// <summary>Retrieves system admin.</summary>
    public static async Task<Admin?> GetSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct) =>
        await GetActiveAccount(db, session, ct) is Admin admin ? admin : null;

    public static bool TryEnum<TEnum>(string? value, out TEnum? result) where TEnum : struct, Enum
    {
        result = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!Enum.TryParse<TEnum>(value.Trim(), true, out var parsed) ||
            !Enum.IsDefined(parsed) ||
            !string.Equals(Enum.GetName(parsed), value.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        result = parsed;
        return true;
    }

    /// <summary>Maps the environment keys used by TaskMind.Apps to repository environments.</summary>
    public static bool TryProjectEnvironment(
        string? value, out ProjectEnvironmentType? environment)
    {
        environment = value?.Trim().ToLowerInvariant() switch
        {
            "dev" or "development" => ProjectEnvironmentType.Dev,
            "test" or "testing" => ProjectEnvironmentType.Test,
            "prod" or "product" or "production" => ProjectEnvironmentType.Product,
            _ => null
        };
        return environment.HasValue;
    }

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

    /// <summary>Attempts to member status.</summary>
    public static bool TryMemberStatus(string? value, out string? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value) || value.Equals("All", StringComparison.OrdinalIgnoreCase))
            return true;
        if (value.Equals("Active", StringComparison.OrdinalIgnoreCase)) status = "Active";
        else if (value.Equals("Left", StringComparison.OrdinalIgnoreCase)) status = "Left";
        else return false;
        return true;
    }

    /// <summary>Determines whether create is permitted.</summary>
    public static async Task<bool> CanCreate(
        IApplicationDbContext db,
        Account account,
        ProjectSourceType source,
        Guid? ownerId,
        CancellationToken ct)
    {
        if (source == ProjectSourceType.OpenSource)
            return ownerId is null && account is not Admin;
        if (ownerId is null) return false;
        if (source == ProjectSourceType.Company)
            return account is AdminCompany adminCompany &&
                   adminCompany.CompanyId == ownerId &&
                   await db.Companies.AnyAsync(company =>
                       company.Id == ownerId && company.IsVerified && company.Status == EntityStatus.Active, ct);
        return account is AdminSchool adminSchool &&
               adminSchool.SchoolId == ownerId &&
               await db.Schools.AnyAsync(school =>
                   school.Id == ownerId && school.IsVerified && school.Status == EntityStatus.Active, ct);
    }

    /// <summary>Performs the is organization admin operation.</summary>
    public static async Task<bool> IsOrganizationAdmin(
        IApplicationDbContext db,
        Account? account,
        Project project,
        CancellationToken ct)
    {
        if (account is AdminCompany adminCompany &&
            project.SourceType == ProjectSourceType.Company &&
            adminCompany.CompanyId == project.OwningEntityId)
            return await db.Companies.AnyAsync(company =>
                company.Id == project.OwningEntityId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct);
        if (account is AdminSchool adminSchool &&
            project.SourceType == ProjectSourceType.School &&
            adminSchool.SchoolId == project.OwningEntityId)
            return await db.Schools.AnyAsync(school =>
                school.Id == project.OwningEntityId &&
                school.IsVerified &&
                school.Status == EntityStatus.Active, ct);
        return false;
    }

    /// <summary>Determines whether manage is permitted.</summary>
    public static async Task<bool> CanManage(
        IApplicationDbContext db,
        Account? account,
        Project project,
        CancellationToken ct)
    {
        if (account is null) return false;
        if (await IsOrganizationAdmin(db, account, project, ct)) return true;
        var member = await db.ProjectMembers.AsNoTracking().AnyAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == project.Id &&
            item.AccountId == account.Id &&
            item.LeftAt == null &&
            (item.Role == ProjectRole.Owner || item.Role == ProjectRole.ProjectManager), ct);
        return member;
    }

    /// <summary>Determines whether manage progress is permitted.</summary>
    public static async Task<bool> CanManageProgress(
        IApplicationDbContext db,
        Account? account,
        Project project,
        CancellationToken ct)
    {
        if (account is null) return false;
        return await db.ProjectMembers.AsNoTracking().AnyAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == project.Id &&
            item.AccountId == account.Id &&
            item.LeftAt == null &&
            (item.Role == ProjectRole.Owner ||
             item.Role == ProjectRole.ProjectManager ||
             item.Role == ProjectRole.TechnicalLeader),
            ct);
    }

    /// <summary>Performs the is active project member operation.</summary>
    public static Task<bool> IsActiveProjectMember(
        IApplicationDbContext db,
        Account? account,
        Guid projectId,
        CancellationToken ct)
    {
        if (account is null) return Task.FromResult(false);
        return db.ProjectMembers.AsNoTracking().AnyAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == projectId &&
            item.AccountId == account.Id &&
            item.LeftAt == null, ct);
    }

    /// <summary>Performs the is project owner operation.</summary>
    public static Task<bool> IsProjectOwner(
        IApplicationDbContext db, Account? account, Guid projectId, CancellationToken ct)
    {
        if (account is null) return Task.FromResult(false);
        return db.ProjectMembers.AsNoTracking().AnyAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == projectId &&
            item.AccountId == account.Id &&
            item.LeftAt == null &&
            item.Role == ProjectRole.Owner, ct);
    }

    /// <summary>Determines whether view is permitted.</summary>
    public static async Task<bool> CanView(
        IApplicationDbContext db,
        Account? account,
        Project project,
        CancellationToken ct)
    {
        if (account is not null &&
            (await CanManage(db, account, project, ct) ||
             await db.ProjectMembers.AsNoTracking().AnyAsync(item =>
                 EF.Property<Guid>(item, "ProjectId") == project.Id &&
                 item.AccountId == account.Id && item.LeftAt == null, ct)))
            return true;
        if (project.ProjectStatus != ProjectStatus.InProgress) return false;
        return project.SourceType switch
        {
            ProjectSourceType.OpenSource => true,
            ProjectSourceType.Company => await db.Companies.AnyAsync(company =>
                company.Id == project.OwningEntityId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct),
            ProjectSourceType.School => await db.Schools.AnyAsync(school =>
                school.Id == project.OwningEntityId &&
                school.IsVerified &&
                school.Status == EntityStatus.Active, ct),
            _ => false
        };
    }

    /// <summary>Performs the is eligible member operation.</summary>
    public static async Task<bool> IsEligibleMember(
        IApplicationDbContext db,
        Account account,
        Project project,
        CancellationToken ct) =>
        account switch
        {
            User => true,
            Staff staff => project.SourceType == ProjectSourceType.Company &&
                           staff.IsActive && staff.CompanyId == project.OwningEntityId,
            Student student => project.SourceType == ProjectSourceType.School &&
                               student.IsActive && student.SchoolId == project.OwningEntityId,
            _ => false
        };

    /// <summary>Performs the status message operation.</summary>
    public static string StatusMessage(Project project, ProjectStatus status, string? reason) =>
        $"Trạng thái dự án đã thay đổi thành {status}." +
        (string.IsNullOrWhiteSpace(reason) ? string.Empty : $" Lý do: {reason.Trim()}");
}
