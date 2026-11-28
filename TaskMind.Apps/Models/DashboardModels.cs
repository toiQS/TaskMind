namespace TaskMind.Apps.Models;

public sealed record DashboardMetric(
    string Title,
    string Value,
    string Caption,
    string Symbol);

public sealed record DashboardActivity(
    string Title,
    string Detail,
    string Status,
    string Time);

public sealed record DashboardShortcut(
    string Title,
    string Description,
    string Symbol);
