namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffProjectChange(
    string Path,
    string Status,
    int Additions,
    int Deletions,
    IReadOnlyList<StaffProjectDiffLine> DiffLines);

