using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record ProposeSkillCommand(SkillProposalRequest Request)
    : IRequest<ServiceResult<Guid>>;
