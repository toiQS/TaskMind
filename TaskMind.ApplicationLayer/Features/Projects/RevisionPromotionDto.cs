namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries revision promotion data returned by application operations.</summary>
public sealed record RevisionPromotionDto(
    Guid RevisionId,
    string Environment,
    Guid ResponsibleAccountId,
    DateTimeOffset PromotedAtUtc);
