namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Contains a page of chat messages and the requested page size.</summary>
public sealed record ChatMessagesPageDto(IReadOnlyCollection<ChatMessageDto> Items, int PageSize);
