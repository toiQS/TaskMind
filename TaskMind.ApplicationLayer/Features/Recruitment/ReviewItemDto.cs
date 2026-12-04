namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record ReviewItemDto(
    Guid Id,
    string TargetType,
    Guid TargetId,
    Guid ReviewerAccountId,
    string ReviewerName,
    int Rating,
    string Comment,
    DateTime CreatedAtUtc);
