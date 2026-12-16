namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Exposes a chat message's content, sender, and lifecycle timestamps.</summary>
public sealed record ChatMessageDto(
    Guid Id,
    Guid SenderAccountId,
    string? Content,
    string Status,
    DateTime SentAtUtc);
