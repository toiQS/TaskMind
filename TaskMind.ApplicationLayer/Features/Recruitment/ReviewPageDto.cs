namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>A page of reviews with paging information.</summary>
public sealed record ReviewPageDto(
    IReadOnlyCollection<ReviewItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    double? AverageRating);
