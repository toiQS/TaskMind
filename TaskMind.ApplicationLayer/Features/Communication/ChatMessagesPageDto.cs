namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record ChatMessagesPageDto(IReadOnlyCollection<ChatMessageDto> Items, int PageSize);
