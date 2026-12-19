namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project environment data returned by application operations.</summary>
public sealed record ProjectEnvironmentDto(
    Guid Id,
    string Environment,
    string RepositoryPath,
    string Branch,
    Guid? CurrentRevisionId,
    bool IsConfigured);
