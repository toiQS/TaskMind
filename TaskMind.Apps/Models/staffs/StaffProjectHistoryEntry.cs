namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffProjectHistoryEntry(
    string Author,
    string Message,
    string Time,
    int FilesChanged);

