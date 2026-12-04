using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record PullProjectWorkspaceCommand(Guid ProjectId, Guid WorkspaceId)
    : IRequest<ServiceResult<ProjectWorkspaceSnapshotDto>>;
