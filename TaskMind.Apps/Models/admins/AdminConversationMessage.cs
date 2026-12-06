namespace TaskMind.Apps.Models.Admins;

public sealed record AdminConversationMessage(
    string Id,
    string SenderName,
    string Content,
    DateTime SentAtUtc,
    bool IsWithdrawn = false)
{
    public string SentAtLabel => SentAtUtc.ToLocalTime().ToString("dd/MM HH:mm");
    public string DisplayContent => IsWithdrawn ? "Tin nhắn đã được thu hồi." : Content;
}

