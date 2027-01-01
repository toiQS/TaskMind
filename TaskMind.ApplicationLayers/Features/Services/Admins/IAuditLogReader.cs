using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record AuditLogItemDto(Guid Id, Guid? ActorAccountId, string Action, string EntityType,
    string? EntityId, DateTime CreatedAtUtc);

public interface IAuditLogReader
{
    Task<PageResult<AuditLogItemDto>> ListAsync(Guid? actorId, string? entityType, DateTimeOffset? from,
        DateTimeOffset? to, int page, int pageSize, CancellationToken ct);
}
