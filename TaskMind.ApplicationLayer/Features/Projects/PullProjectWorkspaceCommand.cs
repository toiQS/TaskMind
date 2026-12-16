using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to pull a project workspace.</summary>
public sealed record PullProjectWorkspaceCommand(Guid ProjectId, Guid WorkspaceId)
    : IRequest<ServiceResult<ProjectWorkspaceSnapshotDto>>;
