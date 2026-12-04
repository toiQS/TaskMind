namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record ReviewPageDto(
    IReadOnlyCollection<ReviewItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    double? AverageRating);
