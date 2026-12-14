namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a paginated result containing project revision records.</summary>
public sealed record ProjectRevisionPageDto(
    IReadOnlyCollection<ProjectRevisionDto> Items, int Page, int PageSize, int TotalCount);
