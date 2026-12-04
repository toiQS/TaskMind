using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record LeaveProjectCommand(Guid ProjectId, Guid MemberId)
    : IRequest<ServiceResult>;
