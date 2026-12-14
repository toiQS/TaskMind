using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to create a skill level-up request.</summary>
public sealed record CreateSkillLevelUpRequestCommand(SkillLevelUpRequestBody Request)
    : IRequest<ServiceResult<Guid>>;
