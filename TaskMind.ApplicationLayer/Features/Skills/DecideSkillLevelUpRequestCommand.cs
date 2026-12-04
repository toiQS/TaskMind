using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record DecideSkillLevelUpRequestCommand(Guid RequestId, bool Approve, string? Reason)
    : IRequest<ServiceResult>;
