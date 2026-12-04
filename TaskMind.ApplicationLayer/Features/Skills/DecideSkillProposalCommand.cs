using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record DecideSkillProposalCommand(Guid SkillId, bool Approve, string? Reason)
    : IRequest<ServiceResult>;
