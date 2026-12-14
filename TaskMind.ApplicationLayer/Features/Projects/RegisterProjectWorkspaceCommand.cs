using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to register a project workspace.</summary>
public sealed record RegisterProjectWorkspaceCommand(Guid ProjectId, RegisterProjectWorkspaceRequest Request)
    : IRequest<ServiceResult<ProjectWorkspaceDto>>;
