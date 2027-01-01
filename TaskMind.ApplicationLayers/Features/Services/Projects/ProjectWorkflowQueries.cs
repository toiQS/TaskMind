using MediatR;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed record ListPersonalProjectMembersQuery(Guid ProjectId)
    : IRequest<ServiceResult<IReadOnlyList<PersonalProjectMemberInfo>>>;

public sealed record ListPersonalProjectMilestonesQuery(Guid ProjectId)
    : IRequest<ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>>;

public sealed record ListCompanyProjectMembersQuery(Guid CompanyId, Guid CompanyProjectId)
    : IRequest<ServiceResult<IReadOnlyList<CompanyProjectMemberInfo>>>;

public sealed record ListCompanyProjectMilestonesQuery(Guid CompanyId, Guid CompanyProjectId)
    : IRequest<ServiceResult<IReadOnlyList<ProjectMilestoneInfo>>>;

public sealed record GetCompanyProjectRepositoryQuery(Guid CompanyId, Guid CompanyProjectId)
    : IRequest<ServiceResult<ProjectRepositoryInfo>>;
