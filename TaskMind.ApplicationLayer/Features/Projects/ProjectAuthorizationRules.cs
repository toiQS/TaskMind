using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

internal static partial class ProjectRules
{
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
        {
            if (!await db.Companies.AnyAsync(company =>
                    company.Id == ownerId && company.IsVerified && company.Status == EntityStatus.Active, ct))
                return false;
            return account switch
            {
                AdminCompany adminCompany => adminCompany.CompanyId == ownerId,
                Staff staff => staff.IsActive &&
                               staff.CompanyId == ownerId &&
                               staff.DepartmentRole == StaffDepartmentRole.ProjectManagement,
                _ => false
            };
        }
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
        if (project.SourceType == ProjectSourceType.Company &&
            account is Staff
            {
                IsActive: true,
                DepartmentRole: StaffDepartmentRole.ProjectManagement
            } staff &&
            staff.CompanyId == project.OwningEntityId &&
            await db.Companies.AnyAsync(company =>
                company.Id == project.OwningEntityId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct))
            return true;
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
        if (project.SourceType == ProjectSourceType.Company &&
            account is Staff
            {
                IsActive: true,
                DepartmentRole: StaffDepartmentRole.ProjectManagement
            } staff &&
            staff.CompanyId == project.OwningEntityId &&
            await db.Companies.AnyAsync(company =>
                company.Id == project.OwningEntityId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active, ct))
            return true;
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
}
