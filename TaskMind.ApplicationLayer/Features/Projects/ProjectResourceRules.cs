using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

internal static class ProjectResourceRules
{
    /// <summary>Determines whether access repository is permitted.</summary>
    public static async Task<bool> CanAccessRepository(
        IApplicationDbContext db, Account? account, Project project, CancellationToken ct)
    {
        if (account is null) return false;
        if (await ProjectRules.CanManage(db, account, project, ct)) return true;
        return await db.ProjectMembers.AsNoTracking().AnyAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == project.Id &&
            item.AccountId == account.Id && item.LeftAt == null, ct);
    }

    /// <summary>Retrieves active member.</summary>
    public static Task<ProjectMember?> GetActiveMember(
        IApplicationDbContext db, Guid projectId, Guid accountId, CancellationToken ct) =>
        db.ProjectMembers.SingleOrDefaultAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == projectId &&
            item.AccountId == accountId && item.LeftAt == null, ct);

    /// <summary>Performs the revoke member workspaces async operation.</summary>
    public static async Task RevokeMemberWorkspacesAsync(
        IApplicationDbContext db, Guid projectId, Guid accountId, CancellationToken ct)
    {
        var repositoryId = await db.ProjectRepositories.Where(item => item.ProjectId == projectId)
            .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(ct);
        if (!repositoryId.HasValue) return;
        var workspaces = await db.LocalProjectWorkspaces.Where(item =>
            item.RepositoryId == repositoryId.Value &&
            item.AccountId == accountId &&
            item.WorkspaceStatus == LocalWorkspaceStatus.Active).ToListAsync(ct);
        foreach (var workspace in workspaces) workspace.Revoke();
    }

    /// <summary>Performs the revoke project workspaces async operation.</summary>
    public static async Task RevokeProjectWorkspacesAsync(
        IApplicationDbContext db, Guid projectId, CancellationToken ct)
    {
        var repositoryId = await db.ProjectRepositories.Where(item => item.ProjectId == projectId)
            .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(ct);
        if (!repositoryId.HasValue) return;
        var workspaces = await db.LocalProjectWorkspaces.Where(item =>
            item.RepositoryId == repositoryId.Value &&
            item.WorkspaceStatus == LocalWorkspaceStatus.Active).ToListAsync(ct);
        foreach (var workspace in workspaces) workspace.Revoke();
    }

    /// <summary>Performs the revoke account workspaces async operation.</summary>
    public static async Task RevokeAccountWorkspacesAsync(
        IApplicationDbContext db, Guid accountId, CancellationToken ct)
    {
        var projectIds = await db.ProjectMembers.Where(item => item.AccountId == accountId)
            .Select(item => EF.Property<Guid>(item, "ProjectId"))
            .Distinct()
            .ToListAsync(ct);
        if (projectIds.Count == 0) return;
        var repositoryIds = await db.ProjectRepositories
            .Where(item => projectIds.Contains(item.ProjectId))
            .Select(item => item.Id)
            .ToListAsync(ct);
        if (repositoryIds.Count == 0) return;
        var workspaces = await db.LocalProjectWorkspaces.Where(item =>
            repositoryIds.Contains(item.RepositoryId) &&
            item.AccountId == accountId &&
            item.WorkspaceStatus == LocalWorkspaceStatus.Active).ToListAsync(ct);
        foreach (var workspace in workspaces) workspace.Revoke();
    }
}
