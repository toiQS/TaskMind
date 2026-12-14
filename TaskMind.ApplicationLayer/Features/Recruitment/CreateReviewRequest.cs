namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Target type and identifier, rating, and optional review comment.</summary>
public sealed record CreateReviewRequest(string TargetType, Guid TargetId, int Rating, string? Comment);
