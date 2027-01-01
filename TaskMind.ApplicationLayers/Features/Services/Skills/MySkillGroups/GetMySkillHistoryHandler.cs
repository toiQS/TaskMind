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

/// <summary>Lịch sử là các bài thi đã đạt và đã ghi nhận kết quả.</summary>
public sealed class GetMySkillHistoryHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<GetMySkillHistoryQuery, ServiceResult<PageResult<SkillResult>>>
{
    public async Task<ServiceResult<PageResult<SkillResult>>> Handle(GetMySkillHistoryQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<PageResult<SkillResult>>.Unauthorized();

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var source = from attempt in db.TestAttempts.AsNoTracking()
                     join paper in db.TestPapers.AsNoTracking() on attempt.TestPaperId equals paper.Id
                     join skill in db.Skills.AsNoTracking() on paper.SkillId equals skill.Id
                     where attempt.UserId == userId && attempt.IsResultApplied && attempt.IsPassed == true
                     orderby attempt.UpdateAt descending
                     select new { skill.Id, skill.SkillName, skill.Category, paper.Level };
        var total = await source.CountAsync(ct);
        var rows = await source.Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return ServiceResult<PageResult<SkillResult>>.Success(new(
            rows.Select(r => new SkillResult(r.Id, r.SkillName, r.Level.ToString(), r.Category.ToString()))
                .ToArray(), page, size, total));
    }
}
