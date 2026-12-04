namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectMemberPageDto(
    IReadOnlyCollection<ProjectMemberDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
