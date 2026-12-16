namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>A review's author, target, rating, comment, and creation details.</summary>
public sealed record ReviewItemDto(
    Guid Id,
    string TargetType,
    Guid TargetId,
    Guid ReviewerAccountId,
    string ReviewerName,
    int Rating,
    string Comment,
    DateTime CreatedAtUtc);
