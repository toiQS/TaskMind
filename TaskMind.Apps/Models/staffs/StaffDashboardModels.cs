namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffSectionMenuItem(string Key, string Title, string Symbol);

public sealed record StaffOverviewMetric(string Title, string Value, string Caption, string Symbol);

public sealed record StaffActivity(string Title, string Detail, string Status, string Time);

public sealed record StaffProject(
    string Title,
    string Description,
    string Role,
    string Status,
    string UpdatedAt);

public sealed record StaffJobApplication(
    string Position,
    string Company,
    string Status,
    string UpdatedAt);

public sealed record StaffConversation(
    string Name,
    string Context,
    string LastMessage,
    string LastMessageTime,
    int UnreadCount);

public sealed record StaffProfileField(string Label, string Value);
