namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>A page of job applications with paging information.</summary>
public sealed record JobApplicationPageDto(
    IReadOnlyCollection<JobApplicationItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
