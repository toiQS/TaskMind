namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record RevisionPromotionDto(
    Guid RevisionId,
    string Environment,
    Guid ResponsibleAccountId,
    DateTimeOffset PromotedAtUtc);
