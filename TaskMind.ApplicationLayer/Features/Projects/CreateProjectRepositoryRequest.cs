namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields required to create a project repository.</summary>
public sealed record CreateProjectRepositoryRequest(string StorageProvider, string StorageRootRef);
