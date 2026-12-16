namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Contains a page of chat groups and pagination metadata.</summary>
public sealed record ChatGroupPageDto(
    IReadOnlyCollection<ChatGroupDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
