using MediatR;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Projects;

public sealed record CreatePersonalProjectCommand(string Title, string Description)
    : IRequest<ServiceResult<ProjectSummary>>;

public sealed record CreateCompanyProjectCommand(Guid CompanyId, string Title, string Description)
    : IRequest<ServiceResult<ProjectSummary>>;

public sealed record UpdateCompanyProjectCommand(Guid CompanyId, Guid CompanyProjectId, string Title, string Description)
    : IRequest<ServiceResult<ProjectSummary>>;

public sealed record ChangePersonalProjectStatusCommand(Guid ProjectId, ProjectStatus Status)
    : IRequest<ServiceResult<ProjectSummary>>;

public sealed record ChangeCompanyProjectStatusCommand(Guid CompanyId, Guid CompanyProjectId, ProjectStatus Status)
    : IRequest<ServiceResult<ProjectSummary>>;
