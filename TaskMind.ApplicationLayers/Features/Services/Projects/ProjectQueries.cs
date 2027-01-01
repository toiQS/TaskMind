using MediatR;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed record ListMyProjectsQuery : IRequest<ServiceResult<IReadOnlyList<ProjectSummary>>>;

public sealed record GetPersonalProjectQuery(Guid ProjectId) : IRequest<ServiceResult<ProjectSummary>>;

public sealed record GetCompanyProjectQuery(Guid CompanyId, Guid CompanyProjectId)
    : IRequest<ServiceResult<ProjectSummary>>;
