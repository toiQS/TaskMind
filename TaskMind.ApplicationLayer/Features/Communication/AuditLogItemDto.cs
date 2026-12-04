namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AuditLogItemDto(
    Guid Id,
    Guid ActorAccountId,
    string Action,
    string EntityType,
    Guid EntityId,
    DateTime CreatedAtUtc);
