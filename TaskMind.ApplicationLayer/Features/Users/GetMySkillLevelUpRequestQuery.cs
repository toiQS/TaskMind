using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Users.Dtos;

namespace TaskMind.ApplicationLayer.Features.Users;

/// <summary>Criteria for retrieving one of the signed-in user's level-up requests.</summary>
public sealed record GetMySkillLevelUpRequestQuery(Guid RequestId)
    : IRequest<ServiceResult<PersonalSkillLevelUpRequestDto>>;
