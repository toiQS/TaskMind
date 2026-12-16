namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a paginated result containing project records.</summary>
public sealed record ProjectPageDto(
    IReadOnlyCollection<ProjectDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
