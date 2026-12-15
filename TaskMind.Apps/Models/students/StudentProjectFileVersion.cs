namespace TaskMind.Apps.Models.Students;

public sealed record StudentProjectFileVersion(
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
