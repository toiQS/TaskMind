using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record PushProjectRevisionCommand(Guid ProjectId, PushProjectRevisionRequest Request)
    : IRequest<ServiceResult<Guid>>;
