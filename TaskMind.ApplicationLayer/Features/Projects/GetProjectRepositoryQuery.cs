using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query that retrieves a project repository.</summary>
public sealed record GetProjectRepositoryQuery(Guid ProjectId)
    : IRequest<ServiceResult<ProjectRepositoryDto>>;
