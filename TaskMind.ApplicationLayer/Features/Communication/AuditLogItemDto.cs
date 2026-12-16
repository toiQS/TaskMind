namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Represents one recorded chat access or moderation audit entry.</summary>
public sealed record AuditLogItemDto(
    Guid Id,
    Guid ActorAccountId,
    string Action,
    string EntityType,
    Guid EntityId,
    DateTime CreatedAtUtc);
