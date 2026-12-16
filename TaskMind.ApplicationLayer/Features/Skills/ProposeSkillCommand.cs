using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to submit a skill proposal for review.</summary>
public sealed record ProposeSkillCommand(SkillProposalRequest Request)
    : IRequest<ServiceResult<Guid>>;
