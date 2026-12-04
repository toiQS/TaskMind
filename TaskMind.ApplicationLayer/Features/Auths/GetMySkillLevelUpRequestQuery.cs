using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record GetMySkillLevelUpRequestQuery(Guid RequestId)
    : IRequest<ServiceResult<PersonalSkillLevelUpRequestDto>>;
