using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to revoke a project workspace.</summary>
public sealed record RevokeProjectWorkspaceCommand(Guid ProjectId, Guid WorkspaceId)
    : IRequest<ServiceResult>;
