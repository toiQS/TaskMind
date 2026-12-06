namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffProjectEnvironment(
    string Key,
    string Title,
    string SourcePath,
    IReadOnlyList<StaffProjectChange> Changes,
    IReadOnlyList<StaffProjectHistoryEntry> History,
    IReadOnlyList<string> Logs);

