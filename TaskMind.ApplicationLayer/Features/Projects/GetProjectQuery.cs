using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query that retrieves a project.</summary>
public sealed record GetProjectQuery(Guid ProjectId) : IRequest<ServiceResult<ProjectDto>>;
