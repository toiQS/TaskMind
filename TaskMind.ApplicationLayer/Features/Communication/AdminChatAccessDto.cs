namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Combines group details with the message page returned for administrator access.</summary>
public sealed record AdminChatAccessDto(ChatGroupDto Chat, ChatMessagesPageDto Messages);
