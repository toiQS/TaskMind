using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Communication;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListSchoolManagementAuditQuery(Guid SchoolId, int Page, int PageSize)
    : IRequest<ServiceResult<AuditLogPageDto>>;

public sealed class ListSchoolManagementAuditHandler
    : IRequestHandler<ListSchoolManagementAuditQuery, ServiceResult<AuditLogPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListSchoolManagementAuditHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AuditLogPageDto>> Handle(
        ListSchoolManagementAuditQuery query, CancellationToken ct)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<AuditLogPageDto>.Forbidden();
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<AuditLogPageDto>.Failure("Thông tin phân trang không hợp lệ.");

        var school = await _db.Schools.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == query.SchoolId, ct);
        if (school is null) return ServiceResult<AuditLogPageDto>.NotFound("Không tìm thấy trường học.");
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == accountId.Value, ct);
        var canView = account is Admin { IsVerified: true, Status: EntityStatus.Active } ||
                      account is AdminSchool { IsVerified: true, Status: EntityStatus.Active } schoolAdmin &&
                      schoolAdmin.SchoolId == school.Id && school.IsVerified &&
                      school.Status == EntityStatus.Active;
        if (!canView) return ServiceResult<AuditLogPageDto>.Forbidden();

        var logs = _db.AuditLogs.AsNoTracking()
            .Where(item => item.EntityType == "School" && item.EntityId == school.Id);
        var totalCount = await logs.CountAsync(ct);
        var items = await logs.OrderByDescending(item => item.CreatedAtUtc).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .Select(item => new AuditLogItemDto(
                item.Id, item.ActorAccountId, item.Action, item.EntityType, item.EntityId, item.CreatedAtUtc))
            .ToArrayAsync(ct);
        return ServiceResult<AuditLogPageDto>.Success(
            new AuditLogPageDto(items, query.Page, query.PageSize, totalCount));
    }
}
