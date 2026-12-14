using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to approve or reject a skill level-up request.</summary>
public sealed record DecideSkillLevelUpRequestCommand(Guid RequestId, bool Approve, string? Reason)
    : IRequest<ServiceResult>;
