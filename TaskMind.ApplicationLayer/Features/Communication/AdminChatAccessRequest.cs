namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Request body describing the administrator's reason and chat-history page.</summary>
public sealed record AdminChatAccessRequest(string Reason, DateTimeOffset? Before = null, int PageSize = 20);
