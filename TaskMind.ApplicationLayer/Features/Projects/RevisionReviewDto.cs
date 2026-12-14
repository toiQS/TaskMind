namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries revision review data returned by application operations.</summary>
public sealed record RevisionReviewDto(
    Guid ReviewerAccountId,
    string ReviewerRole,
    string Result,
    string Comment,
    DateTimeOffset ReviewedAtUtc);
