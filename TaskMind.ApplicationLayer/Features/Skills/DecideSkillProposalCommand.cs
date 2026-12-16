using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to approve or reject a proposed skill.</summary>
public sealed record DecideSkillProposalCommand(Guid SkillId, bool Approve, string? Reason)
    : IRequest<ServiceResult>;
