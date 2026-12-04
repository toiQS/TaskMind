namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectPageDto(
    IReadOnlyCollection<ProjectDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
