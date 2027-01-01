using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Admins;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class AuditLogReader(ApplicationDbContext db) : IAuditLogReader
{
    public async Task<PageResult<AuditLogItemDto>> ListAsync(Guid? actorId, string? entityType,
        DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize, CancellationToken ct)
    {
        var (p, s) = Paging.Normalize(page, pageSize);
        var source = db.AuditTrails.AsNoTracking();
        if (actorId is { } actor) source = source.Where(a => a.UserId == actor);
        if (!string.IsNullOrWhiteSpace(entityType)) source = source.Where(a => a.EntityName == entityType);
        if (from is { } f) { var utc = f.ToUniversalTime(); source = source.Where(a => a.DateUtc >= utc); }
        if (to is { } t) { var utc = t.ToUniversalTime(); source = source.Where(a => a.DateUtc <= utc); }

        var total = await source.CountAsync(ct);
        var rows = await source.OrderByDescending(a => a.DateUtc).Skip((p - 1) * s).Take(s).ToListAsync(ct);
        return new(rows.Select(a => new AuditLogItemDto(a.Id, a.UserId, a.TrailType.ToString(), a.EntityName,
            a.PrimaryKey, a.DateUtc.UtcDateTime)).ToArray(), p, s, total);
    }
}
