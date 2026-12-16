namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Request body containing the text of a chat message.</summary>
public sealed record SendChatMessageRequest(string Content);
