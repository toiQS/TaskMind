namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields required to register a project workspace.</summary>
public sealed record RegisterProjectWorkspaceRequest(string DeviceName, string Environment);
