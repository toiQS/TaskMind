using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

internal static class SkillWorkflowRules
{
    public static async Task<Account?> GetActiveAccount(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct)
    {
        var id = session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    public static async Task<Admin?> GetSystemAdmin(
        IApplicationDbContext db, ICurrentSessionProvider session, CancellationToken ct) =>
        await GetActiveAccount(db, session, ct) as Admin;

    public static bool TryCategory(string? value, out SkillCategory category) =>
        Enum.TryParse(value?.Trim(), true, out category) &&
        Enum.IsDefined(category) &&
        string.Equals(Enum.GetName(category), value?.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool TryOptionalLevel(string? value, out SkillLevel? level)
    {
        level = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!Enum.TryParse<SkillLevel>(value.Trim(), true, out var parsed) ||
            !Enum.IsDefined(parsed) ||
            !string.Equals(Enum.GetName(parsed), value.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        level = parsed;
        return true;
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

    public static bool TryReflectionStatus(string? value, out SkillReflectionStatus? status)
    {
        status = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!Enum.TryParse<SkillReflectionStatus>(value.Trim(), true, out var parsed) ||
            !Enum.IsDefined(parsed) ||
            !string.Equals(Enum.GetName(parsed), value.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        status = parsed;
        return true;
    }

    public static async Task<bool> CanEndorse(
        IApplicationDbContext db,
        Account account,
        Guid requesterAccountId,
        Guid requesterUserId,
        CancellationToken ct)
    {
        if (account is AdminCompany adminCompany)
            return await db.Companies.AnyAsync(item => item.Id == adminCompany.CompanyId &&
                    item.IsVerified && item.Status == EntityStatus.Active, ct) &&
                   await db.Staffs.AnyAsync(item => item.LinkedUserId == requesterUserId &&
                       item.CompanyId == adminCompany.CompanyId && item.IsActive, ct);
        if (account is AdminSchool adminSchool)
            return await db.Schools.AnyAsync(item => item.Id == adminSchool.SchoolId &&
                    item.IsVerified && item.Status == EntityStatus.Active, ct) &&
                   (await db.Students.AnyAsync(item => item.LinkedUserId == requesterUserId &&
                        item.SchoolId == adminSchool.SchoolId && item.IsActive, ct) ||
                    await db.Teachers.AnyAsync(item => item.LinkedUserId == requesterUserId &&
                        item.SchoolId == adminSchool.SchoolId && item.IsActive, ct));
        var requesterAccountIds = await db.Accounts.Where(item => item.Id == requesterAccountId)
            .Select(item => item.Id).ToArrayAsync(ct);
        var requesterStaffIds = await db.Staffs.Where(item =>
                item.LinkedUserId == requesterUserId && item.IsActive)
            .Select(item => item.Id).ToArrayAsync(ct);
        var memberIds = requesterAccountIds.Concat(requesterStaffIds).ToArray();
        return await db.ProjectMembers.AnyAsync(manager =>
            manager.AccountId == account.Id && manager.LeftAt == null &&
            (manager.Role == ProjectRole.Owner || manager.Role == ProjectRole.ProjectManager ||
             manager.Role == ProjectRole.TechnicalLeader) &&
            db.ProjectMembers.Any(member =>
                EF.Property<Guid>(member, "ProjectId") == EF.Property<Guid>(manager, "ProjectId") &&
                member.AccountId != account.Id && memberIds.Contains(member.AccountId) &&
                member.LeftAt == null), ct);
    }

    public static async Task<bool> CanManageCompanyReflection(
        IApplicationDbContext db, Account actor, Guid companyId, Guid? projectId, CancellationToken ct)
    {
        if (actor is AdminCompany adminCompany && adminCompany.CompanyId == companyId)
            return await db.Companies.AnyAsync(item => item.Id == companyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (actor is Staff
            {
                IsActive: true,
                IsVerified: true,
                Status: EntityStatus.Active,
                DepartmentRole: StaffDepartmentRole.ProjectManagement
            } staff &&
            staff.CompanyId == companyId &&
            !await db.Companies.AnyAsync(item => item.Id == companyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return false;
        if (!projectId.HasValue) return false;
        var project = await db.Projects.SingleOrDefaultAsync(item =>
            item.Id == projectId && item.SourceType == ProjectSourceType.Company &&
            item.OwningEntityId == companyId, ct);
        if (project is null) return false;
        return await db.ProjectMembers.AnyAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == project.Id &&
            item.AccountId == actor.Id && item.LeftAt == null &&
            (item.Role == ProjectRole.Owner || item.Role == ProjectRole.ProjectManager), ct);
    }

    public static async Task<Guid[]> GetManagedReflectionProjectIds(
        IApplicationDbContext db, Account actor, Guid companyId, CancellationToken ct) =>
        await db.Projects.Where(project =>
                project.SourceType == ProjectSourceType.Company &&
                project.OwningEntityId == companyId &&
                db.ProjectMembers.Any(member =>
                    EF.Property<Guid>(member, "ProjectId") == project.Id &&
                    member.AccountId == actor.Id && member.LeftAt == null &&
                    (member.Role == ProjectRole.Owner || member.Role == ProjectRole.ProjectManager)))
            .Select(project => project.Id)
            .ToArrayAsync(ct);

    public static async Task<bool> CanViewReflection(
        IApplicationDbContext db, Account actor, CompanySkillReflectionRequest request, CancellationToken ct)
    {
        if (actor is AdminCompany adminCompany && adminCompany.CompanyId == request.CompanyId)
            return await db.Companies.AnyAsync(item => item.Id == request.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct);
        var userId = actor switch
        {
            User user => user.Id,
            Staff staff when staff.IsActive => staff.LinkedUserId,
            Student student when student.IsActive => student.LinkedUserId,
            Teacher teacher when teacher.IsActive => teacher.LinkedUserId,
            AdminCompany companyAdmin => companyAdmin.LinkedUserId,
            AdminSchool schoolAdmin => schoolAdmin.LinkedUserId,
            _ => Guid.Empty
        };
        if (userId == request.UserId) return true;
        return request.ProjectId.HasValue &&
               await CanManageCompanyReflection(db, actor, request.CompanyId, request.ProjectId, ct);
    }

    public static SkillReflectionItemDto ToDto(CompanySkillReflectionRequest item) => new(
        item.Id, item.CompanyId, item.UserId, item.StaffAccountId, item.SkillId,
        item.ReflectionType.ToString(), item.ProposedLevel?.ToString(),
        item.CurrentLevelAtRequest?.ToString(), item.ProjectId, item.EvidenceDescription,
        item.IncidentFrequency, item.ResponsibleAccountId, item.RequestStatus.ToString(),
        item.AssignedTestPaperId, item.VerificationSubmissionId, item.ResultLevel?.ToString(),
        item.RejectionReason, item.CreatedAtUtc, item.ResolvedAtUtc);
}
