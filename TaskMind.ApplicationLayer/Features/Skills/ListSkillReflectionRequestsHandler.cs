using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to list skill reflection requests.</summary>
public sealed class ListSkillReflectionRequestsHandler :
    IRequestHandler<ListSkillReflectionRequestsQuery, ServiceResult<PagedResultDto<SkillReflectionItemDto>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListSkillReflectionRequestsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to list skill reflection requests.</summary>
    public async Task<ServiceResult<PagedResultDto<SkillReflectionItemDto>>> Handle(
        ListSkillReflectionRequestsQuery query, CancellationToken ct)
    {
        if (!SkillWorkflowRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<PagedResultDto<SkillReflectionItemDto>>.Failure("Page phải từ 1 trở lên và PageSize phải từ 1 đến 100.");
        if (!SkillWorkflowRules.TryReflectionStatus(query.Status, out var status))
            return ServiceResult<PagedResultDto<SkillReflectionItemDto>>.Failure("Trạng thái phản ánh không hợp lệ.");
        var actor = await SkillWorkflowRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<PagedResultDto<SkillReflectionItemDto>>.Forbidden();
        var managedProjectIds = await SkillWorkflowRules.GetManagedReflectionProjectIds(
            _db, actor, query.CompanyId, ct);
        var isCompanyAdmin = actor is AdminCompany adminCompany &&
                             adminCompany.CompanyId == query.CompanyId &&
                             await _db.Companies.AnyAsync(item => item.Id == query.CompanyId &&
                                 item.IsVerified && item.Status == EntityStatus.Active, ct);
        var isSystemAdmin = await SkillWorkflowRules.GetSystemAdmin(_db, _session, ct) is not null;
        if (!isCompanyAdmin && !isSystemAdmin && managedProjectIds.Length == 0)
            return ServiceResult<PagedResultDto<SkillReflectionItemDto>>.Forbidden("Không có quyền xem yêu cầu phản ánh của công ty.");
        var requests = _db.CompanySkillReflectionRequests.AsNoTracking()
            .Where(item => item.CompanyId == query.CompanyId);
        if (!isCompanyAdmin && !isSystemAdmin)
            requests = requests.Where(item => item.ProjectId.HasValue &&
                                               managedProjectIds.Contains(item.ProjectId.Value));
        if (status.HasValue) requests = requests.Where(item => item.RequestStatus == status.Value);
        var total = await requests.CountAsync(ct);
        var pageItems = await requests.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
            .Skip(skip).Take(query.PageSize).ToArrayAsync(ct);
        var items = pageItems.Select(SkillWorkflowRules.ToDto).ToArray();
        return ServiceResult<PagedResultDto<SkillReflectionItemDto>>.Success(
            new PagedResultDto<SkillReflectionItemDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = total
            });
    }
}
