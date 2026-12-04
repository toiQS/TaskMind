namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record JobApplicationPageDto(
    IReadOnlyCollection<JobApplicationItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
