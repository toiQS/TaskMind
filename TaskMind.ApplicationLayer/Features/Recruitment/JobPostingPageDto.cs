namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>A page of job postings with paging information.</summary>
public sealed record JobPostingPageDto(
    IReadOnlyCollection<JobPostingDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
