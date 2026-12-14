using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Criteria for retrieving the signed-in user's level-up requests.</summary>
public sealed record ListMySkillLevelUpRequestsQuery(
    string? Status = null,
    int Page = 1,
    int PageSize = 20) : IRequest<ServiceResult<PersonalSkillLevelUpRequestsDto>>;
