namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AdminChatAccessRequest(string Reason, DateTimeOffset? Before = null, int PageSize = 20);
