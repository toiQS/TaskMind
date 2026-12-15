using System.IO;
using System.Text;

namespace TaskMind.Apps.Utilities;

public sealed class LocalProjectFileStorage
{
    public const int MaximumContentSizeBytes = 1_048_576;

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private readonly string _dataDirectory;
    private readonly LocalStorage<List<StoredProjectFileMetadata>> _metadataStorage;

    public LocalProjectFileStorage(string environmentPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentPath);

        var root = Path.GetFullPath(environmentPath);
        var appDataPath = Path.Combine(root, ".taskmind");
        _dataDirectory = Path.Combine(appDataPath, "data_projects");
        _metadataStorage = new LocalStorage<List<StoredProjectFileMetadata>>(
            "project_files", appDataPath);
    }

    public IReadOnlyList<LocalStoredProjectFileVersion> LoadVersions()
    {
        var metadata = _metadataStorage.Load() ?? [];
        return metadata
            .OrderByDescending(item => item.UploadedAt)
            .Select(item =>
            {
                var contentPath = GetContentPath(item.StorageObjectId);
                var content = StrictUtf8.GetString(File.ReadAllBytes(contentPath));
                return new LocalStoredProjectFileVersion(
                    item.FileName,
                    item.TargetPath,
                    item.Version,
                    item.UploadedBy,
                    item.Description,
                    item.UploadedAt,
                    content,
                    item.IsHidden,
                    StorageObjectId: item.StorageObjectId);
            })
            .ToArray();
    }

    public async Task<LocalStoredProjectFileVersion> SaveVersionAsync(
        string targetPath,
        string version,
        string uploadedBy,
        string description,
        DateTime uploadedAt,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadedBy);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(description);

        targetPath = NormalizeTargetPath(targetPath);
        var fileName = Path.GetFileName(targetPath);
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Đường dẫn tệp không hợp lệ.", nameof(targetPath));

        var contentBytes = StrictUtf8.GetBytes(content);
        if (contentBytes.Length > MaximumContentSizeBytes)
            throw new InvalidDataException("Nội dung file vượt quá giới hạn 1 MB.");

        var storageObjectId = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(_dataDirectory);

        var contentPath = GetContentPath(storageObjectId);
        var temporaryPath = contentPath + ".tmp";
        await using (var destination = new FileStream(
            temporaryPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            await destination.WriteAsync(contentBytes, cancellationToken);
            await destination.FlushAsync(cancellationToken);
        }

        File.Move(temporaryPath, contentPath);

        var metadata = _metadataStorage.Load() ?? [];
        for (var index = 0; index < metadata.Count; index++)
        {
            if (string.Equals(
                    metadata[index].TargetPath,
                    targetPath,
                    StringComparison.OrdinalIgnoreCase))
            {
                metadata[index] = metadata[index] with { IsHidden = true };
            }
        }

        metadata.Add(new StoredProjectFileMetadata(
            storageObjectId,
            fileName,
            targetPath,
            version,
            uploadedBy,
            description,
            uploadedAt,
            false));
        _metadataStorage.Save(metadata);

        return new LocalStoredProjectFileVersion(
            fileName,
            targetPath,
            version,
            uploadedBy,
            description,
            uploadedAt,
            content,
            false,
            StorageObjectId: storageObjectId);
    }

    public async Task<LocalStoredProjectFileVersion> RestoreVersionAsync(
        string storageObjectId,
        string uploadedBy,
        DateTime uploadedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageObjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadedBy);

        var metadata = _metadataStorage.Load() ?? [];
        var source = metadata.SingleOrDefault(item => item.StorageObjectId == storageObjectId);
        if (source is null || !source.IsHidden)
            throw new InvalidOperationException("Không tìm thấy phiên bản cũ cần khôi phục.");

        var sourcePath = GetContentPath(source.StorageObjectId);
        var content = StrictUtf8.GetString(
            await File.ReadAllBytesAsync(sourcePath, cancellationToken));

        var nextVersion = metadata
            .Where(item => string.Equals(
                item.TargetPath,
                source.TargetPath,
                StringComparison.OrdinalIgnoreCase))
            .Select(item => GetVersionNumber(item.Version))
            .DefaultIfEmpty(0)
            .Max() + 1;

        return await SaveVersionAsync(
            source.TargetPath,
            $"v{nextVersion}",
            uploadedBy,
            $"Khôi phục từ phiên bản {source.Version}",
            uploadedAt,
            content,
            cancellationToken);
    }

    private string GetContentPath(string storageObjectId)
    {
        if (!Guid.TryParseExact(storageObjectId, "N", out _))
            throw new InvalidDataException("Mã lưu trữ file không hợp lệ.");

        return Path.Combine(_dataDirectory, $"{storageObjectId}.dat");
    }

    private static int GetVersionNumber(string version) =>
        int.TryParse(version.TrimStart('v', 'V'), out var number) ? number : 0;

    private static string NormalizeTargetPath(string targetPath)
    {
        var normalizedPath = targetPath.Trim().Replace('\\', '/');
        if (normalizedPath.Length == 0 ||
            Path.IsPathRooted(normalizedPath) ||
            normalizedPath.Split('/').Any(segment => segment is "" or "." or ".."))
        {
            throw new ArgumentException(
                "Đường dẫn tệp phải là đường dẫn tương đối hợp lệ bên trong mã nguồn.",
                nameof(targetPath));
        }

        return normalizedPath;
    }

    public sealed record StoredProjectFileMetadata(
        string StorageObjectId,
        string FileName,
        string TargetPath,
        string Version,
        string UploadedBy,
        string Description,
        DateTime UploadedAt,
        bool IsHidden);
}

public sealed record LocalStoredProjectFileVersion(
    string FileName,
    string TargetPath,
    string Version,
    string UploadedBy,
    string Description,
    DateTime UploadedAt,
    string Content,
    bool IsHidden,
    string? GoogleDriveFileId = null,
    string? StorageObjectId = null);
