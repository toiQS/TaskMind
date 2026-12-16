using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Handles the workflow to retrieve one of the signed-in user's skill level-up requests.</summary>
public sealed class GetMySkillLevelUpRequestHandler :
    IRequestHandler<GetMySkillLevelUpRequestQuery, ServiceResult<PersonalSkillLevelUpRequestDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public GetMySkillLevelUpRequestHandler(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to retrieve one of the signed-in user's skill level-up requests.</summary>
    public async Task<ServiceResult<PersonalSkillLevelUpRequestDto>> Handle(
        GetMySkillLevelUpRequestQuery query,
        CancellationToken cancellationToken)
    {
        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<PersonalSkillLevelUpRequestDto>.Forbidden(accountResult.Message);

        var request = await _dbContext.SkillLevelUpRequests.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == query.RequestId && item.UserId == accountResult.Data.UserId,
                cancellationToken);
        if (request is null)
            return ServiceResult<PersonalSkillLevelUpRequestDto>.NotFound(
                "Không tìm thấy yêu cầu nâng kỹ năng.");

        var skillName = await _dbContext.Skills.AsNoTracking()
            .Where(skill => skill.Id == request.SkillId)
            .Select(skill => skill.SkillName)
            .SingleOrDefaultAsync(cancellationToken);
        return ServiceResult<PersonalSkillLevelUpRequestDto>.Success(
            ListMySkillLevelUpRequestsHandler.MapSkillLevelUpRequest(
                request,
                skillName is null
                    ? new Dictionary<Guid, string>()
                    : new Dictionary<Guid, string> { [request.SkillId] = skillName }));
    }
}
