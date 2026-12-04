namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record JobPostingPageDto(
    IReadOnlyCollection<JobPostingDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
