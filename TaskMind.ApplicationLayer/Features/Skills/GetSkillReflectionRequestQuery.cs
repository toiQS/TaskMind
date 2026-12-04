using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record GetSkillReflectionRequestQuery(Guid RequestId)
    : IRequest<ServiceResult<SkillReflectionItemDto>>;
