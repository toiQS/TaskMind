using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record ReviewSkillReflectionRequestCommand(Guid RequestId, bool Accept, string? Reason)
    : IRequest<ServiceResult>;
