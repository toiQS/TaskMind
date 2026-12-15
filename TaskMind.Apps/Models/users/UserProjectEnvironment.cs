namespace TaskMind.Apps.Models.Users;

public sealed record UserProjectEnvironment(
    string Key,
    string Title,
    string SourcePath,
    IReadOnlyList<UserProjectChange> Changes,
    IReadOnlyList<UserProjectHistoryEntry> History,
    IReadOnlyList<string> Logs);

public sealed record UserProjectChange(
    string Path,
    string Status,
    int Additions,
    int Deletions,
    IReadOnlyList<UserProjectDiffLine> DiffLines);

public sealed record UserProjectDiffLine(string Kind, string OldLine, string NewLine, string Text);

public sealed record UserProjectHistoryEntry(
    string Author,
    string Message,
    string Time,
    int FilesChanged);

public sealed record UserProjectFileVersion(
    string FileName,
    string TargetPath,
    string Version,
    string UploadedBy,
    string Description,
    DateTime UploadedAt,
    string Content,
    bool IsHidden,
    string? GoogleDriveFileId = null,
    string? StorageObjectId = null)
{
    public string VersionStatus => IsHidden ? "Lịch sử" : "Hiện tại";
}
