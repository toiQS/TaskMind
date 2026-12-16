namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project environment data returned by application operations.</summary>
public sealed record ProjectEnvironmentDto(string Environment, Guid? CurrentRevisionId);
