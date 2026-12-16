using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Criteria for retrieving the signed-in user's skills.</summary>
public sealed record GetMySkillsQuery : IRequest<ServiceResult<UserSkillsDto>>;

/// <summary>Handles the workflow to retrieve the signed-in user's skills.</summary>
public sealed class GetMySkillsHandler :
    IRequestHandler<GetMySkillsQuery, ServiceResult<UserSkillsDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public GetMySkillsHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to retrieve the signed-in user's skills.</summary>
    public async Task<ServiceResult<UserSkillsDto>> Handle(
        GetMySkillsQuery query,
        CancellationToken cancellationToken)
    {
        var accountResult = await SkillAccountResolver.ResolveAsync(_dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess)
            return ServiceResult<UserSkillsDto>.Forbidden(accountResult.Message);

        var profile = await _dbContext.SkillProfiles
            .AsNoTracking()
            .Include(skillProfile => skillProfile.Records)
            .ThenInclude(record => record.Endorsements)
            .SingleOrDefaultAsync(skillProfile => skillProfile.UserId == accountResult.Data.UserId, cancellationToken);
        if (profile is null || profile.Records.Count == 0)
            return ServiceResult<UserSkillsDto>.Success(new UserSkillsDto());

        var skillIds = profile.Records.Select(record => record.SkillId).ToArray();
        var skillsById = await _dbContext.Skills
            .AsNoTracking()
            .Where(skill => skillIds.Contains(skill.Id))
            .ToDictionaryAsync(skill => skill.Id, cancellationToken);

        var items = profile.Records
            .Where(record => skillsById.ContainsKey(record.SkillId))
            .Select(record =>
            {
                var skill = skillsById[record.SkillId];
                return new UserSkillDto
                {
                    SkillId = skill.Id,
                    Name = skill.SkillName,
                    Category = skill.Category.ToString(),
                    Level = record.Level.ToString(),
                    EndorsementCount = record.EndorsementCount,
                    EndorserIds = record.EndorserIds.ToArray()
                };
            })
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return ServiceResult<UserSkillsDto>.Success(new UserSkillsDto { Items = items });
    }
}
