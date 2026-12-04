namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record CreateReviewRequest(string TargetType, Guid TargetId, int Rating, string? Comment);
