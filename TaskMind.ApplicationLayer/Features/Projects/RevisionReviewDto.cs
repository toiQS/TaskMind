namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record RevisionReviewDto(
    Guid ReviewerAccountId,
    string ReviewerRole,
    string Result,
    string Comment,
    DateTimeOffset ReviewedAtUtc);
