using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed record ProjectSummary(
    Guid Id,
    Guid ProjectId,
    string Type,
    string Title,
    string Description,
    string Status,
    Guid? CompanyId,
    Guid? OwnerUserId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static ProjectSummary From(PersonalProject project) =>
        new(project.Id, project.ProjectId, "Personal", project.Project.Title, project.Project.Description,
            project.Project.ProjectStatus.ToString(), null, project.OwnerUserId,
            project.Project.CreateAt, project.Project.UpdateAt);

    public static ProjectSummary From(CompanyProject project, Guid? ownerUserId = null) =>
        new(project.Id, project.ProjectId, "Company", project.Project.Title, project.Project.Description,
            project.Project.ProjectStatus.ToString(), project.CompanyId,
            ownerUserId ?? project.Members.FirstOrDefault(member => member.IsActive &&
                member.Role == ProjectRole.Owner)?.CompanyMember?.UserId,
            project.Project.CreateAt, project.Project.UpdateAt);
}

public sealed record CreatePersonalProjectRequest(string Title, string Description);
public sealed record CreateCompanyProjectRequest(string Title, string Description);
public sealed record UpdateCompanyProjectRequest(string Title, string Description);
public sealed record ChangeProjectStatusRequest(ProjectStatus Status);

public sealed record PersonalProjectMemberInfo(Guid UserId, bool IsActive, bool IsPending, bool IsRequest);

public sealed record CompanyProjectMemberInfo(
    Guid ProjectMemberId, Guid UserId, ProjectRole Role, bool IsActive);

public sealed record ProjectRequirementInfo(
    Guid Id, string Title, int Weight, Guid? AssigneeMemberId, Guid? AssigneeUserId,
    Guid? TechnologySkillId, bool IsCompleted);

public sealed record ProjectMilestoneInfo(
    Guid Id, string Title, DateTimeOffset? DueAtUtc, int ProgressPercent,
    IReadOnlyList<ProjectRequirementInfo> Requirements);

public sealed record ProjectEnvironmentInfo(string Type, Guid? CurrentRevisionId);

public sealed record ProjectRevisionReviewInfo(
    Guid ReviewerMemberId, ProjectRole ReviewerRole, ProjectRole ApprovedAs,
    ProjectEnvironmentType Target, RevisionReviewResult Result, string Comment);

public sealed record ProjectRevisionInfo(
    Guid Id, Guid? ParentRevisionId, Guid AuthorMemberId, Guid? AuthorUserId,
    string Message, DateTimeOffset CommittedAtUtc, bool IsRedacted, bool IsRejected,
    IReadOnlyList<RevisionFile> Files, IReadOnlyList<ProjectRevisionReviewInfo> Reviews);

public sealed record ProjectWorkspaceInfo(
    Guid Id, Guid MemberId, string DeviceName, LocalWorkspaceStatus Status,
    Guid? BaseRevisionId, IReadOnlyList<Guid> SyncedRevisionIds);

public sealed record ProjectPromotionInfo(
    Guid RevisionId, ProjectEnvironmentType Target, Guid ActorMemberId, DateTimeOffset PromotedAtUtc);

public sealed record ProjectRepositoryInfo(
    Guid Id, ProjectStorageProvider StorageProvider, string StorageRootRef,
    IReadOnlyList<ProjectEnvironmentInfo> Environments,
    IReadOnlyList<ProjectRevisionInfo> Revisions,
    IReadOnlyList<ProjectWorkspaceInfo> Workspaces,
    IReadOnlyList<ProjectPromotionInfo> Promotions);

public sealed record InvitePersonalProjectMemberRequest(Guid UserId);
public sealed record RespondPersonalProjectInvitationRequest(bool Accept);
public sealed record RespondPersonalProjectJoinRequest(bool Accept);
public sealed record AddProjectMilestoneRequest(string Title, DateTimeOffset? DueAtUtc);
public sealed record AddProjectRequirementRequest(string Title, int Weight, Guid? TechnologySkillId);
public sealed record AssignPersonalRequirementRequest(Guid UserId);
public sealed record AssignCompanyRequirementRequest(Guid ProjectMemberId);
public sealed record AddCompanyProjectMemberRequest(Guid UserId, ProjectRole Role);
public sealed record ChangeCompanyProjectMemberRoleRequest(ProjectRole Role);
public sealed record ChangeCompanyProjectOwnerRequest(Guid ProjectMemberId);
public sealed record CreateCompanyProjectRepositoryRequest(
    ProjectStorageProvider StorageProvider, string StorageRootRef);
public sealed record RegisterCompanyProjectWorkspaceRequest(string DeviceName);
public sealed record CommitProjectRevisionRequest(
    Guid? ExpectedParentId, string Message, IReadOnlyCollection<RevisionFile> Files);
public sealed record ReviewProjectRevisionRequest(
    ProjectEnvironmentType Target, RevisionReviewResult Result, string? Comment);
public sealed record PromoteProjectRevisionRequest(ProjectEnvironmentType Target);
public sealed record SyncProjectWorkspaceRequest(Guid RevisionId);
