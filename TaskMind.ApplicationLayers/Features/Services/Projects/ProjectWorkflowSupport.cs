using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

internal static class ProjectWorkflowSupport
{
    public static Task<PersonalProject?> LoadPersonalProject(
        IApplicationDbContext db, Guid projectId, CancellationToken ct) =>
        db.PersonalProjects
            .AsSplitQuery()
            .Include(project => project.Project).ThenInclude(project => project.Milestones)
                .ThenInclude(milestone => milestone.Requirements)
            .Include(project => project.Members)
            .Include(project => project.Chat).ThenInclude(chat => chat!.Members)
            .SingleOrDefaultAsync(project => project.Id == projectId &&
                project.Status == EntityStatus.Active, ct);

    public static Task<Company?> LoadCompany(
        IApplicationDbContext db, Guid companyId, Guid companyProjectId, CancellationToken ct) =>
        db.Companies
            .AsSplitQuery()
            .Include(company => company.Members)
            .Include(company => company.Departments).ThenInclude(department => department.Members)
            .Include(company => company.Chats).ThenInclude(chat => chat.Members)
            .Include(company => company.Projects).ThenInclude(project => project.Project)
                .ThenInclude(project => project.Milestones).ThenInclude(milestone => milestone.Requirements)
            .Include(company => company.Projects).ThenInclude(project => project.Members)
                .ThenInclude(member => member.CompanyMember)
            .Include(company => company.Projects).ThenInclude(project => project.Acceptances)
            .Include(company => company.Projects).ThenInclude(project => project.Repository)
                .ThenInclude(repository => repository!.Environments).ThenInclude(environment => environment.CurrentRevision)
                    .ThenInclude(revision => revision!.Reviews)
            .Include(company => company.Projects).ThenInclude(project => project.Repository)
                .ThenInclude(repository => repository!.History)
            .Include(company => company.Projects).ThenInclude(project => project.Repository)
                .ThenInclude(repository => repository!.Workspaces).ThenInclude(workspace => workspace.SyncLogs)
            .SingleOrDefaultAsync(company => company.Id == companyId &&
                company.Projects.Any(project => project.Id == companyProjectId), ct);

    public static CompanyProject? FindCompanyProject(Company? company, Guid companyProjectId) =>
        company?.Projects.SingleOrDefault(project => project.Id == companyProjectId);

    public static bool CanReadCompanyProject(Company company, CompanyProject project, Guid userId)
    {
        if (company.Status != EntityStatus.Active || project.Status != EntityStatus.Active) return false;
        var companyMember = company.Members.FirstOrDefault(member =>
            member.UserId == userId && member.Status == EntityStatus.Active);
        return companyMember is not null &&
            project.Members.Any(member => member.IsActive && member.CompanyMemberId == companyMember.Id);
    }

    public static bool CanReadPersonalProject(PersonalProject project, Guid userId) =>
        project.Status == EntityStatus.Active &&
        (project.OwnerUserId == userId ||
         project.Members.Any(member => member.UserId == userId && member.LeftAtUtc is null));

    public static PersonalProjectMemberInfo Map(PersonalProjectMember member) =>
        new(member.UserId, member.IsActive, member.IsPending, member.IsRequest);

    public static CompanyProjectMemberInfo Map(CompanyProjectMember member) =>
        new(member.Id, member.CompanyMember.UserId, member.Role, member.IsActive);

    public static IReadOnlyList<ProjectMilestoneInfo> MapMilestones(PersonalProject project) =>
        project.Project.Milestones.Select(milestone =>
            MapMilestone(milestone, memberId =>
                project.Members.FirstOrDefault(member => member.Id == memberId)?.UserId)).ToArray();

    public static IReadOnlyList<ProjectMilestoneInfo> MapMilestones(CompanyProject project) =>
        project.Project.Milestones.Select(milestone =>
            MapMilestone(milestone, memberId =>
                project.Members.FirstOrDefault(member => member.Id == memberId)?.CompanyMember.UserId)).ToArray();

    public static ProjectMilestoneInfo MapMilestone(
        ProjectMilestone milestone, Func<Guid?, Guid?> mapAssignee) =>
        new(milestone.Id, milestone.Title, milestone.DueAtUtc, milestone.ProgressPercent,
            milestone.Requirements.Select(requirement => new ProjectRequirementInfo(
                requirement.Id, requirement.Title, requirement.Weight, requirement.AssigneeMemberId,
                mapAssignee(requirement.AssigneeMemberId), requirement.SkillId, requirement.IsCompleted)).ToArray());

    public static ProjectRequirementInfo MapRequirement(
        ProjectMilestoneRequirement requirement, Func<Guid?, Guid?> mapAssignee) =>
        new(requirement.Id, requirement.Title, requirement.Weight, requirement.AssigneeMemberId,
            mapAssignee(requirement.AssigneeMemberId), requirement.SkillId, requirement.IsCompleted);

    public static ProjectWorkspaceInfo MapWorkspace(LocalProjectWorkspace workspace) =>
        new(workspace.Id, workspace.MemberId, workspace.DeviceName, workspace.WorkspaceStatus,
            workspace.BaseRevisionId, workspace.SyncLogs.Select(log => log.RevisionId).ToArray());

    public static ProjectRevisionInfo MapRevision(ProjectRevision revision) =>
        new(revision.Id, revision.ParentRevisionId, revision.AuthorMemberId,
            revision.AuthorMember?.CompanyMember?.UserId, revision.Message, revision.CommittedAtUtc,
            revision.IsRedacted, revision.IsRejected, revision.Files.ToArray(),
            revision.Reviews.Select(review => new ProjectRevisionReviewInfo(review.ReviewerMemberId,
                review.ReviewerRole, review.ApprovedAs, review.Target, review.Result, review.Comment)).ToArray());

    public static ProjectRevisionInfo MapRevision(ProjectRevision revision, Guid? authorUserId) =>
        MapRevision(revision) with { AuthorUserId = authorUserId ?? revision.AuthorMember?.CompanyMember?.UserId };

    public static ProjectRepositoryInfo MapRepository(
        ProjectRepository repository, IReadOnlyList<ProjectRevisionInfo>? revisions = null) =>
        new(repository.Id, repository.StorageProvider, repository.StorageRootRef,
            repository.Environments.Select(environment =>
                new ProjectEnvironmentInfo(environment.Type.ToString(), environment.CurrentRevisionId)).ToArray(),
            revisions ?? Array.Empty<ProjectRevisionInfo>(),
            repository.Workspaces.Select(MapWorkspace).ToArray(),
            repository.History.Select(promotion => new ProjectPromotionInfo(
                promotion.RevisionId, promotion.Target, promotion.ActorMemberId, promotion.PromotedAtUtc)).ToArray());

    public static ServiceResult<TOut> ToResult<TOut>(ServiceResult result) =>
        result.IsSuccess ? ServiceResult<TOut>.Failure(result.Message) :
        result.IsNotFound ? ServiceResult<TOut>.NotFound(result.Message) :
        result.IsUnauthorized ? ServiceResult<TOut>.Unauthorized(result.Message) :
        result.IsForbidden ? ServiceResult<TOut>.Forbidden(result.Message) :
        result.IsConflict ? ServiceResult<TOut>.Conflict(result.Message) :
        result.IsError ? ServiceResult<TOut>.Error(result.Message) :
        ServiceResult<TOut>.Failure(result.Message);

    public static ServiceResult<TOut> ToResult<TOut, TSource>(ServiceResult<TSource> result) =>
        result.IsSuccess ? ServiceResult<TOut>.Failure(result.Message) :
        result.IsNotFound ? ServiceResult<TOut>.NotFound(result.Message) :
        result.IsUnauthorized ? ServiceResult<TOut>.Unauthorized(result.Message) :
        result.IsForbidden ? ServiceResult<TOut>.Forbidden(result.Message) :
        result.IsConflict ? ServiceResult<TOut>.Conflict(result.Message) :
        result.IsError ? ServiceResult<TOut>.Error(result.Message) :
        ServiceResult<TOut>.Failure(result.Message);

    public static ServiceResult<TOut> ToResult<TOut, TSource>(
        ServiceResult<TSource> result, Func<TSource, TOut> map)
    {
        if (!result.IsSuccess || result.Data is null) return ToResult<TOut, TSource>(result);
        return ServiceResult<TOut>.Success(map(result.Data), result.Message);
    }

}
