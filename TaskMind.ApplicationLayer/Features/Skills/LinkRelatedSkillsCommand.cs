using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record LinkRelatedSkillsCommand(Guid SkillId, IReadOnlyCollection<Guid> SkillIds)
    : IRequest<ServiceResult>;
