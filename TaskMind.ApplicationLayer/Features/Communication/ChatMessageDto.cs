namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record ChatMessageDto(
    Guid Id,
    Guid SenderAccountId,
    string? Content,
    string Status,
    DateTime SentAtUtc);
