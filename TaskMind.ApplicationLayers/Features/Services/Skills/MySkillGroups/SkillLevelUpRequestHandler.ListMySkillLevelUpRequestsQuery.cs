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

public sealed partial class SkillLevelUpRequestHandler
{
    public async Task<ServiceResult<PageResult<SkillLevelRequestSummary>>> Handle(
        ListMySkillLevelUpRequestsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<SkillLevelRequestSummary>>.Unauthorized();
        var isAdmin = session.GetWorkspace()?.Kind == WorkspaceKind.Admin;
        if (query.UserId is not null && !isAdmin)
            return ServiceResult<PageResult<SkillLevelRequestSummary>>.Forbidden("Chỉ quản trị viên được xem yêu cầu của người dùng khác.");

        var targetUserId = query.UserId ?? userId;
        var source = from request in db.SkillLevelUpRequests.AsNoTracking()
                     join skill in db.Skills.AsNoTracking() on request.SkillId equals skill.Id
                     where request.UserId == targetUserId
                     orderby request.CreateAt descending
                     select new SkillLevelRequestSummary(
                         request.Id,
                         request.SkillId,
                         skill.SkillName,
                         request.RequestedLevel.ToString(),
                         request.Progress.ToString(),
                         request.RejectionReason);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var items = await source.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<SkillLevelRequestSummary>>.Success(new(items, page, size, total));
    }
}
