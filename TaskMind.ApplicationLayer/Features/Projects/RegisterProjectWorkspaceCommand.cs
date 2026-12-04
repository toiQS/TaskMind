using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record RegisterProjectWorkspaceCommand(Guid ProjectId, RegisterProjectWorkspaceRequest Request)
    : IRequest<ServiceResult<ProjectWorkspaceDto>>;
