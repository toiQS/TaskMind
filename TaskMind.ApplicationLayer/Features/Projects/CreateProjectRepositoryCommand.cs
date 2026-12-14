using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to create a project repository.</summary>
public sealed record CreateProjectRepositoryCommand(Guid ProjectId, CreateProjectRepositoryRequest Request)
    : IRequest<ServiceResult<Guid>>;
