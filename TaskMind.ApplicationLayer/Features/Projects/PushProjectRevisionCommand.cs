using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to push a project revision.</summary>
public sealed record PushProjectRevisionCommand(Guid ProjectId, PushProjectRevisionRequest Request)
    : IRequest<ServiceResult<Guid>>;
