using MediatR;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed record InvitePersonalProjectMemberCommand(Guid ProjectId, Guid UserId)
    : IRequest<ServiceResult<PersonalProjectMemberInfo>>;

public sealed record RespondPersonalProjectInvitationCommand(Guid ProjectId, bool Accept)
    : IRequest<ServiceResult<PersonalProjectMemberInfo>>;

public sealed record RequestPersonalProjectJoinCommand(Guid ProjectId)
    : IRequest<ServiceResult<PersonalProjectMemberInfo>>;

public sealed record RespondPersonalProjectJoinCommand(Guid ProjectId, Guid UserId, bool Accept)
    : IRequest<ServiceResult<PersonalProjectMemberInfo>>;

public sealed record RemovePersonalProjectMemberCommand(Guid ProjectId, Guid UserId)
    : IRequest<ServiceResult>;

public sealed record AddPersonalProjectMilestoneCommand(
    Guid ProjectId, string Title, DateTimeOffset? DueAtUtc)
    : IRequest<ServiceResult<ProjectMilestoneInfo>>;

public sealed record AddPersonalProjectRequirementCommand(
    Guid ProjectId, Guid MilestoneId, string Title, int Weight, Guid? TechnologySkillId)
    : IRequest<ServiceResult<ProjectRequirementInfo>>;

public sealed record AssignPersonalProjectRequirementCommand(
    Guid ProjectId, Guid RequirementId, Guid UserId)
    : IRequest<ServiceResult<ProjectRequirementInfo>>;

public sealed record CompletePersonalProjectRequirementCommand(Guid ProjectId, Guid RequirementId)
    : IRequest<ServiceResult<ProjectRequirementInfo>>;

public sealed record AddCompanyProjectMemberCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid UserId, ProjectRole Role)
    : IRequest<ServiceResult<CompanyProjectMemberInfo>>;

public sealed record RemoveCompanyProjectMemberCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid ProjectMemberId) : IRequest<ServiceResult>;

public sealed record ChangeCompanyProjectMemberRoleCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid ProjectMemberId, ProjectRole Role)
    : IRequest<ServiceResult<CompanyProjectMemberInfo>>;

public sealed record ChangeCompanyProjectOwnerCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid ProjectMemberId)
    : IRequest<ServiceResult<CompanyProjectMemberInfo>>;

public sealed record AddCompanyProjectMilestoneCommand(
    Guid CompanyId, Guid CompanyProjectId, string Title, DateTimeOffset? DueAtUtc)
    : IRequest<ServiceResult<ProjectMilestoneInfo>>;

public sealed record AddCompanyProjectRequirementCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid MilestoneId,
    string Title, int Weight, Guid? TechnologySkillId)
    : IRequest<ServiceResult<ProjectRequirementInfo>>;

public sealed record AssignCompanyProjectRequirementCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid RequirementId, Guid ProjectMemberId)
    : IRequest<ServiceResult<ProjectRequirementInfo>>;

public sealed record CompleteCompanyProjectRequirementCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid RequirementId)
    : IRequest<ServiceResult<ProjectRequirementInfo>>;

public sealed record CreateCompanyProjectRepositoryCommand(
    Guid CompanyId, Guid CompanyProjectId,
    ProjectStorageProvider StorageProvider, string StorageRootRef)
    : IRequest<ServiceResult<ProjectRepositoryInfo>>;

public sealed record CommitCompanyProjectRevisionCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid? ExpectedParentId,
    string Message, IReadOnlyCollection<RevisionFile> Files)
    : IRequest<ServiceResult<ProjectRevisionInfo>>;

public sealed record ReviewCompanyProjectRevisionCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid RevisionId,
    ProjectEnvironmentType Target,
    RevisionReviewResult Result, string? Comment)
    : IRequest<ServiceResult<ProjectRevisionInfo>>;

public sealed record PromoteCompanyProjectRevisionCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid RevisionId,
    ProjectEnvironmentType Target)
    : IRequest<ServiceResult<ProjectRepositoryInfo>>;

public sealed record RollbackCompanyProjectRevisionCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid RevisionId)
    : IRequest<ServiceResult<ProjectRepositoryInfo>>;

public sealed record RedactCompanyProjectRevisionCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid RevisionId)
    : IRequest<ServiceResult<ProjectRevisionInfo>>;

public sealed record RegisterCompanyProjectWorkspaceCommand(
    Guid CompanyId, Guid CompanyProjectId, string DeviceName)
    : IRequest<ServiceResult<ProjectWorkspaceInfo>>;

public sealed record SyncCompanyProjectWorkspaceCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid WorkspaceId, Guid RevisionId)
    : IRequest<ServiceResult<ProjectWorkspaceInfo>>;

public sealed record RevokeCompanyProjectWorkspaceCommand(
    Guid CompanyId, Guid CompanyProjectId, Guid WorkspaceId)
    : IRequest<ServiceResult<ProjectWorkspaceInfo>>;
