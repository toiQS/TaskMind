using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record PromoteProjectRevisionCommand(
    Guid ProjectId, PromoteProjectRevisionRequest Request)
    : IRequest<ServiceResult>;
