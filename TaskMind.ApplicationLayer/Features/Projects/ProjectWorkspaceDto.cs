namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project workspace data returned by application operations.</summary>
public sealed record ProjectWorkspaceDto(
    Guid Id,
    string DeviceName,
    string Environment,
    Guid? BaseRevisionId,
    string Status,
    DateTimeOffset LastSyncedAtUtc);
