namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectWorkspaceDto(
    Guid Id,
    string DeviceName,
    string Environment,
    Guid? BaseRevisionId,
    string Status,
    DateTimeOffset LastSyncedAtUtc);
