using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles administrator queries for chat audit logs.</summary>
public sealed class ListAuditLogsHandler : IRequestHandler<ListAuditLogsQuery, ServiceResult<AuditLogPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListAuditLogsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Checks administrator access and returns the matching audit-log page.</summary>
    public async Task<ServiceResult<AuditLogPageDto>> Handle(ListAuditLogsQuery query, CancellationToken ct)
    {
        if (await ChatRules.GetSystemAdmin(_db, _session, ct) is null)
            return ServiceResult<AuditLogPageDto>.Forbidden();
        if (!ChatRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<AuditLogPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (query.From.HasValue && query.To.HasValue && query.From > query.To)
            return ServiceResult<AuditLogPageDto>.Failure("Khoảng thời gian lọc không hợp lệ.");
        var logs = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (query.ActorId.HasValue) logs = logs.Where(item => item.ActorAccountId == query.ActorId);
        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim().ToUpperInvariant();
            logs = action == "ADMINCHATACCESS"
                ? logs.Where(item => item.Action.ToUpper() == action ||
                                     item.Action.ToUpper().StartsWith("ADMINCHATACCESS:"))
                : logs.Where(item => item.Action.ToUpper() == action);
        }
        if (query.From.HasValue) logs = logs.Where(item => item.CreatedAtUtc >= query.From.Value.UtcDateTime);
        if (query.To.HasValue) logs = logs.Where(item => item.CreatedAtUtc <= query.To.Value.UtcDateTime);
        var total = await logs.CountAsync(ct);
        var items = await logs.OrderByDescending(item => item.CreatedAtUtc).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .Select(item => new AuditLogItemDto(
                item.Id, item.ActorAccountId, item.Action, item.EntityType, item.EntityId, item.CreatedAtUtc))
            .ToListAsync(ct);
        return ServiceResult<AuditLogPageDto>.Success(
            new AuditLogPageDto(items, query.Page, query.PageSize, total));
    }
}
