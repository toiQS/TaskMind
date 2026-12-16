using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Criteria for retrieving one of the signed-in user's level-up requests.</summary>
public sealed record GetMySkillLevelUpRequestQuery(Guid RequestId)
    : IRequest<ServiceResult<PersonalSkillLevelUpRequestDto>>;
