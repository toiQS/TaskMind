namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record CreateProjectRepositoryRequest(string StorageProvider, string StorageRootRef);
