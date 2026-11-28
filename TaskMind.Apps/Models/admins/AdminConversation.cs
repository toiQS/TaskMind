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

public sealed record AdminConversation(
    string Id,
    string Name,
    string Scope,
    DateTime CreatedAtUtc,
    IReadOnlyList<string> MemberNames,
    IReadOnlyList<AdminConversationMessage> Messages,
    string Status = "Active",
    bool IsMessagesVisible = false,
    string? LastAdminActionLabel = null,
    string? LastActionReason = null)
{
    public string StatusLabel => Status switch
    {
        "Active" => "Đang hoạt động",
        "Deleted" => "Đã xóa",
        _ => Status
    };

    public string MembersSummary => string.Join(" · ", MemberNames);
    public string MemberCountLabel => $"{MemberNames.Count} thành viên";
    public string MessageCountLabel => $"{Messages.Count} tin nhắn";
    public string CreatedAtLabel => CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
    public string LastActivityLabel =>
        Messages.OrderByDescending(message => message.SentAtUtc)
            .FirstOrDefault()?.SentAtLabel ?? CreatedAtLabel;
    public bool HasActiveMessages => Messages.Any(message => !message.IsWithdrawn);
    public bool CanAccessMessages => Status == "Active" && !IsMessagesVisible;
    public bool IsDeleted => Status == "Deleted";
    public bool HasAdminAction => !string.IsNullOrWhiteSpace(LastAdminActionLabel);
    public string LastAdminAction => LastAdminActionLabel ?? string.Empty;
    public string LastAdminReason => LastActionReason ?? string.Empty;
}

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
