using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Describes a stored file version.</summary>
public sealed record StorageFileVersionDto(
    Guid Id,
    string LocalFileId,
    string FileId,
    string Path,
    string? OldFileId,
    string Version,
    bool IsCurrent,
    DateTimeOffset CreatedAtUtc)
{
    public static StorageFileVersionDto FromEntity(StorageFile file) => new(
        file.Id,
        file.LocalFileId,
        file.FileId,
        file.Path,
        file.OldFileId,
        file.Version,
        !file.IsHidden,
        file.CreatedAtUtc);
}
