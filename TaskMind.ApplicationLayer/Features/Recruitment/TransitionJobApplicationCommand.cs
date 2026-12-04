using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record TransitionJobApplicationCommand(Guid ApplicationId, string Status)
    : IRequest<ServiceResult>;
