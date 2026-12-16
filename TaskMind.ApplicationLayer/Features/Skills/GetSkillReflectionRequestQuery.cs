using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Criteria for retrieving a skill reflection request.</summary>
public sealed record GetSkillReflectionRequestQuery(Guid RequestId)
    : IRequest<ServiceResult<SkillReflectionItemDto>>;
