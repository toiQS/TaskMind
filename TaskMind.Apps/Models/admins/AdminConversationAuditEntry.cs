namespace TaskMind.Apps.Models.Admins;

public sealed record AdminConversationAuditEntry(
    string ConversationId,
    string ConversationName,
    string Action,
    string Reason,
    DateTime OccurredAtUtc)
{
    public string EntryLabel =>
        $"{OccurredAtUtc.ToLocalTime():dd/MM HH:mm} · {Action}: {Reason}";
}
