using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed partial class SkillReflectionHandlers
{
    public async Task<ServiceResult<PageResult<SkillReflectionRequestResult>>> Handle(
        ListSkillReflectionRequestsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId)
            return ServiceResult<PageResult<SkillReflectionRequestResult>>.Unauthorized();
        var company = await LoadCompany(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<SkillReflectionRequestResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkills(actorId))
            return ServiceResult<PageResult<SkillReflectionRequestResult>>.Forbidden(
                "Bạn không có quyền xem yêu cầu đánh giá kỹ năng của công ty.");

        var source = from request in db.SkillReflectionRequests.AsNoTracking()
                     join user in db.Users.AsNoTracking() on request.StaffUserId equals user.Id
                     join skill in db.Skills.AsNoTracking() on request.SkillId equals skill.Id
                     where request.CompanyId == query.CompanyId
                     select new { request, user.Profile, skill };
        if (query.StaffId is { } staffId)
            source = source.Where(item => item.request.StaffUserId == staffId);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var rows = await source.OrderByDescending(item => item.request.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var items = rows.Select(item => new SkillReflectionRequestResult(
            item.request.Id,
            item.request.StaffUserId,
            string.Join(" ", new[] { item.Profile.FirstName, item.Profile.LastName }.Where(name => !string.IsNullOrWhiteSpace(name))),
            item.request.SkillId,
            item.skill.SkillName,
            item.request.Progress.ToString(),
            item.request.RejectionReason)).ToArray();
        return ServiceResult<PageResult<SkillReflectionRequestResult>>.Success(
            new(items, page, size, total));
    }
}
