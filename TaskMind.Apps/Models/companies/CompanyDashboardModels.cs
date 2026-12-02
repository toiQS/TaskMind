namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyDashboardMenuItem(
    string Key,
    string Title,
    string Symbol);

public sealed record CompanyDashboardMetric(
    string Title,
    string Value,
    string Caption,
    string Symbol);

public sealed record CompanyActivity(
    string Title,
    string Detail,
    string Status,
    string Time);

public sealed record CompanyWorkspaceEntry(
    string Title,
    string Subtitle,
    string Status,
    string Metadata,
    string Symbol);

public sealed record CompanyConversationMessage(
    string Sender,
    string Content,
    string Time,
    bool IsOutgoing);

public sealed record CompanyConversation(
    string Id,
    string Name,
    string Context,
    string LastMessage,
    string LastMessageTime,
    int UnreadCount,
    IReadOnlyList<CompanyConversationMessage> Messages);
