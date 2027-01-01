using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed class GetMySkillsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<GetMySkillsQuery, ServiceResult<PageResult<SkillResult>>>
{
    public async Task<ServiceResult<PageResult<SkillResult>>> Handle(GetMySkillsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<PageResult<SkillResult>>.Unauthorized();

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var source = from mine in db.UserSkills.AsNoTracking()
                     join skill in db.Skills.AsNoTracking() on mine.SkillId equals skill.Id
                     where mine.UserId == userId
                     orderby skill.SkillName
                     select new { skill.Id, skill.SkillName, skill.Category, mine.Level };
        var total = await source.CountAsync(ct);
        var rows = await source.Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return ServiceResult<PageResult<SkillResult>>.Success(new(
            rows.Select(r => new SkillResult(r.Id, r.SkillName, r.Level.ToString(), r.Category.ToString()))
                .ToArray(), page, size, total));
    }
}
