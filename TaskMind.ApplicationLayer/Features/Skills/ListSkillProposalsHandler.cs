using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to list proposed skills for review.</summary>
public sealed class ListSkillProposalsHandler :
    IRequestHandler<ListSkillProposalsQuery, ServiceResult<PagedResultDto<SkillProposalItemDto>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListSkillProposalsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to list proposed skills for review.</summary>
    public async Task<ServiceResult<PagedResultDto<SkillProposalItemDto>>> Handle(
        ListSkillProposalsQuery query, CancellationToken ct)
    {
        if (await SkillWorkflowRules.GetSystemAdmin(_db, _session, ct) is null)
            return ServiceResult<PagedResultDto<SkillProposalItemDto>>.Forbidden("Chỉ Admin hệ thống mới có quyền xem đề xuất.");
        if (!SkillWorkflowRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<PagedResultDto<SkillProposalItemDto>>.Failure("Page phải từ 1 trở lên và PageSize phải từ 1 đến 100.");

        var status = query.Status?.Trim();
        if (!string.IsNullOrEmpty(status) &&
            !status.Equals("Pending", StringComparison.OrdinalIgnoreCase) &&
            !status.Equals("Approved", StringComparison.OrdinalIgnoreCase) &&
            !status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<PagedResultDto<SkillProposalItemDto>>.Failure("Trạng thái đề xuất không hợp lệ.");

        var skills = _db.Skills.AsNoTracking().Where(item => item.SuggestedBy != string.Empty);
        if (string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase))
            skills = skills.Where(item => !item.IsApproved && item.Status == EntityStatus.Active);
        else if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase))
            skills = skills.Where(item => item.IsApproved && item.Status == EntityStatus.Active);
        else if (string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase))
            skills = skills.Where(item => !item.IsApproved && item.Status == EntityStatus.Deleted);

        var total = await skills.CountAsync(ct);
        var items = await skills.OrderBy(item => item.CreateAt).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .Select(item => new SkillProposalItemDto(
                item.Id, item.SkillName, item.Category.ToString(), item.SuggestedBy,
                item.IsApproved ? "Approved" : item.Status == EntityStatus.Deleted ? "Rejected" : "Pending"))
            .ToArrayAsync(ct);
        return ServiceResult<PagedResultDto<SkillProposalItemDto>>.Success(
            new PagedResultDto<SkillProposalItemDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = total
            });
    }
}
