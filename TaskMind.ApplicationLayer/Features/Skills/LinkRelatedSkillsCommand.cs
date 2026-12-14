using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to associate related skills with a skill.</summary>
public sealed record LinkRelatedSkillsCommand(Guid SkillId, IReadOnlyCollection<Guid> SkillIds)
    : IRequest<ServiceResult>;
