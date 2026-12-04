namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectRepositoryDto(
    Guid Id,
    Guid ProjectId,
    string StorageProvider,
    string StorageRootRef,
    long TotalSize,
    IReadOnlyCollection<ProjectEnvironmentDto> Environments);
