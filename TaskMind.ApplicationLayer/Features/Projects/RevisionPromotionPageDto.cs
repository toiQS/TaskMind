namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record RevisionPromotionPageDto(
    IReadOnlyCollection<RevisionPromotionDto> Items, int Page, int PageSize, int TotalCount);
