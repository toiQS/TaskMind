using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Matches the file metadata displayed by TaskMind.Apps; content is fetched from the storage provider.</summary>
public sealed record StorageFileVersionDto(
    Guid Id,
    string FileName,
    string TargetPath,
    string Version,
    string? UploadedBy,
    string Description,
    DateTime UploadedAt,
    string? Content,
    bool IsHidden,
    string? GoogleDriveFileId,
    string? StorageObjectId)
{
    public static StorageFileVersionDto FromEntity(
        StorageFile file, string? uploadedBy,        bool isGoogleDriveStorage) => new(
        file.Id,
        System.IO.Path.GetFileName(file.Path),
        file.Path,
        file.Version,
        uploadedBy,
        file.Description,
        file.CreatedAtUtc.UtcDateTime,
        null,
        file.IsHidden,
        isGoogleDriveStorage ? file.StorageObjectRef : null,
        file.StorageObjectRef);
}

/// <summary>A page of file metadata for one project environment.</summary>
public sealed record StorageFileVersionPageDto(
    IReadOnlyCollection<StorageFileVersionDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
