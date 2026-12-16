namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a paginated result containing revision promotion records.</summary>
public sealed record RevisionPromotionPageDto(
    IReadOnlyCollection<RevisionPromotionDto> Items, int Page, int PageSize, int TotalCount);
