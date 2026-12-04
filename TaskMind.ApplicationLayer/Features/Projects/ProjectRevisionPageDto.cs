namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectRevisionPageDto(
    IReadOnlyCollection<ProjectRevisionDto> Items, int Page, int PageSize, int TotalCount);
