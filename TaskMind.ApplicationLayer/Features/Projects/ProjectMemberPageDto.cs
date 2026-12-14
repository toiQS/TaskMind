namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a paginated result containing project member records.</summary>
public sealed record ProjectMemberPageDto(
    IReadOnlyCollection<ProjectMemberDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
