namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record ChatGroupPageDto(
    IReadOnlyCollection<ChatGroupDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
