using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record CreateSkillLevelUpRequestCommand(SkillLevelUpRequestBody Request)
    : IRequest<ServiceResult<Guid>>;
