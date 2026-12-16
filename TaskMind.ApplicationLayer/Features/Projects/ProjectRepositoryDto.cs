namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project repository data returned by application operations.</summary>
public sealed record ProjectRepositoryDto(
    Guid Id,
    Guid ProjectId,
    string StorageProvider,
    string StorageRootRef,
    long TotalSize,
    IReadOnlyCollection<ProjectEnvironmentDto> Environments);
