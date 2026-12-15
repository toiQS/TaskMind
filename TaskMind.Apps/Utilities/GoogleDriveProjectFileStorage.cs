using System.IO;
using System.Text;
using System.Text.Json;

namespace TaskMind.Apps.Utilities;

public sealed class GoogleDriveProjectFileStorage(
    string role,
    Guid projectId,
    string environmentKey,
    GoogleDriveStorage? drive = null,
    string? projectName = null)
{
    private const string StoredFilePrefix = ".taskmind-file-";
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly GoogleDriveStorage _drive = drive ?? GoogleDriveStorage.Shared;
    private readonly string? _projectName = string.IsNullOrWhiteSpace(projectName) ? null : projectName.Trim();

    public async Task<IReadOnlyList<LocalStoredProjectFileVersion>> LoadVersionsAsync(
        CancellationToken cancellationToken = default)
    {
        var folderId = await GetEnvironmentFolderIdAsync(cancellationToken);
        var files = await _drive.ListFilesAsync(folderId, cancellationToken);
        var versions = new List<LocalStoredProjectFileVersion>();

        foreach (var file in files.Where(file =>
                     file.Name.StartsWith(StoredFilePrefix, StringComparison.Ordinal) &&
                     file.MimeType == "application/json"))
        {
            versions.Add(await LoadVersionsAsync(file.Id, cancellationToken));
        }

        var latestByPath = versions
            .GroupBy(file => file.TargetPath, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(file => GetVersionNumber(file.Version))
                    .ThenByDescending(file => file.UploadedAt)
                    .First(),
                StringComparer.OrdinalIgnoreCase);

        return versions
            .Select(file => latestByPath[file.TargetPath] == file ? file : file with { IsHidden = true })
            .OrderByDescending(file => file.UploadedAt)
            .ToArray();
    }

    public async Task<LocalStoredProjectFileVersion> LoadVersionsAsync(
        string fileId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileId);

        var bytes = await _drive.DownloadFileContentAsync(fileId, cancellationToken);
        var stored = JsonSerializer.Deserialize<StoredVersion>(bytes, JsonOptions)
                     ?? throw new InvalidDataException($"Metadata phiên bản {fileId} không hợp lệ.");
        ValidateStoredVersion(stored);

        return new LocalStoredProjectFileVersion(
            Path.GetFileName(stored.TargetPath),
            stored.TargetPath,
            stored.Version,
            stored.UploadedBy,
            stored.Description,
            stored.UploadedAt,
            stored.Content,
            false,
            fileId,
            fileId);
    }

    public async Task<LocalStoredProjectFileVersion> SaveVersionAsync(
        string targetPath,
        string uploadedBy,
        string description,
        DateTime uploadedAt,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadedBy);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(content);
        targetPath = NormalizeTargetPath(targetPath);
        if (StrictUtf8.GetByteCount(content) > LocalProjectFileStorage.MaximumContentSizeBytes)
            throw new InvalidDataException("Nội dung file vượt quá giới hạn 1 MB.");

        var previousVersions = (await LoadVersionsAsync(cancellationToken))
            .Where(file => string.Equals(file.TargetPath, targetPath, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var versionNumber = previousVersions
            .Select(file => GetVersionNumber(file.Version))
            .DefaultIfEmpty(0)
            .Max() + 1;
        var version = new LocalStoredProjectFileVersion(
            Path.GetFileName(targetPath)+"-"+$"v{versionNumber}",
            targetPath,
            $"v{versionNumber}",
            uploadedBy,
            description,
            uploadedAt,
            content,
            false);
        var payload = JsonSerializer.SerializeToUtf8Bytes(
            new StoredVersion(
                version.FileName,
                version.TargetPath,
                version.Version,
                version.UploadedBy,
                version.Description,
                version.UploadedAt,
                version.Content),
            JsonOptions);

        if (payload.Length > LocalProjectFileStorage.MaximumContentSizeBytes + 16_384)
            throw new InvalidDataException("Metadata phiên bản vượt quá giới hạn cho phép.");

        var folderId = await GetEnvironmentFolderIdAsync(cancellationToken);
        await using var stream = new MemoryStream(payload, writable: false);
        var fileId = await _drive.UploadAsync(
            folderId,
            $"{StoredFilePrefix}{Guid.NewGuid():N}.json",
            stream,
            "application/json",
            cancellationToken);
        return version with { GoogleDriveFileId = fileId, StorageObjectId = fileId };
    }

    public async Task<LocalStoredProjectFileVersion> RestoreVersionAsync(
        string storageObjectId,
        string uploadedBy,
        DateTime uploadedAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageObjectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadedBy);

        var source = (await LoadVersionsAsync(cancellationToken))
            .SingleOrDefault(item =>
                item.StorageObjectId == storageObjectId && item.IsHidden);
        if (source is null)
            throw new InvalidOperationException("Không tìm thấy phiên bản cũ cần khôi phục.");

        return await SaveVersionAsync(
            source.TargetPath,
            uploadedBy,
            $"Khôi phục từ phiên bản {source.Version}",
            uploadedAt,
            source.Content,
            cancellationToken);
    }

    public async Task<ProjectDirectoryImportResult> ImportLocalDirectoryAsync(
        string sourcePath,
        string uploadedBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadedBy);
        var root = Path.GetFullPath(sourcePath);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Không tìm thấy thư mục mã nguồn: {root}");

        var folderId = await GetEnvironmentFolderIdAsync(cancellationToken);
        var existingVersions = await LoadVersionsAsync(cancellationToken);
        var nextVersions = existingVersions
            .GroupBy(file => file.TargetPath, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Max(file => GetVersionNumber(file.Version)) + 1,
                StringComparer.OrdinalIgnoreCase);
        var skippedFiles = new List<string>();
        var uploadedCount = 0;
        var enumerationOptions = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            IgnoreInaccessible = false
        };

        foreach (var filePath in Directory.EnumerateFiles(root, "*", enumerationOptions))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relativePath = Path.GetRelativePath(root, filePath);
            if (relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(segment => segment.Equals(".taskmind", StringComparison.OrdinalIgnoreCase)))
                continue;

            var targetPath = relativePath.Replace(Path.DirectorySeparatorChar, '/');
            if (new FileInfo(filePath).Length > LocalProjectFileStorage.MaximumContentSizeBytes)
            {
                skippedFiles.Add($"{targetPath}: vượt quá giới hạn 1 MB");
                continue;
            }

            string content;
            try
            {
                content = await File.ReadAllTextAsync(filePath, StrictUtf8, cancellationToken);
            }
            catch (DecoderFallbackException)
            {
                skippedFiles.Add($"{targetPath}: không phải tệp UTF-8 dạng văn bản");
                continue;
            }

            if (StrictUtf8.GetByteCount(content) > LocalProjectFileStorage.MaximumContentSizeBytes)
            {
                skippedFiles.Add($"{targetPath}: vượt quá giới hạn 1 MB");
                continue;
            }

            var versionNumber = nextVersions.TryGetValue(targetPath, out var nextVersion)
                ? nextVersion
                : 1;
            var version = new LocalStoredProjectFileVersion(
                Path.GetFileName(targetPath),
                targetPath,
                $"v{versionNumber}",
                uploadedBy,
                "Khởi tạo từ mã nguồn trên thiết bị",
                DateTime.Now,
                content,
                false);
            try
            {
                await UploadVersionMetadataAsync(folderId, version, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                throw new IOException(
                    $"Tải mã nguồn lên Drive bị dừng sau {uploadedCount} tệp. {exception.Message}",
                    exception);
            }

            uploadedCount++;
            nextVersions[targetPath] = versionNumber + 1;
        }

        return new(uploadedCount, skippedFiles.Count, skippedFiles);
    }

    public async Task<int> CloneLatestFilesAsync(
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        var versions = await LoadVersionsAsync(cancellationToken);
        return await ProjectFileCloneUtility.CloneLatestFilesAsync(
            versions,
            destinationPath,
            cancellationToken);
    }

    public async Task<string> GetEnvironmentFolderIdAsync(CancellationToken cancellationToken = default) =>
        _projectName is null
            ? await _drive.GetProjectEnvironmentFolderAsync(role, projectId, environmentKey, cancellationToken)
            : await _drive.GetProjectEnvironmentFolderAsync(
                role, projectId, _projectName, environmentKey, cancellationToken);

    private async Task UploadVersionMetadataAsync(
        string folderId,
        LocalStoredProjectFileVersion version,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(
            new StoredVersion(
                version.FileName,
                version.TargetPath,
                version.Version,
                version.UploadedBy,
                version.Description,
                version.UploadedAt,
                version.Content),
            JsonOptions);

        if (payload.Length > LocalProjectFileStorage.MaximumContentSizeBytes + 16_384)
            throw new InvalidDataException("Metadata phiên bản vượt quá giới hạn cho phép.");

        await using var stream = new MemoryStream(payload, writable: false);
        await _drive.UploadAsync(
            folderId,
            $"{StoredFilePrefix}{Guid.NewGuid():N}.json",
            stream,
            "application/json",
            cancellationToken);
    }

    private static string NormalizeTargetPath(string targetPath)
    {
        var normalized = targetPath.Trim().Replace('\\', '/');
        if (normalized.Length == 0 ||
            Path.IsPathRooted(normalized) ||
            normalized.Contains(':') ||
            normalized.Split('/').Any(segment => segment is "" or "." or ".."))
            throw new ArgumentException("Đường dẫn file phải là đường dẫn tương đối hợp lệ.", nameof(targetPath));
        return normalized;
    }

    private static int GetVersionNumber(string version) =>
        int.TryParse(version.TrimStart('v', 'V'), out var number) ? number : 0;

    private static void ValidateStoredVersion(StoredVersion stored)
    {
        if (string.IsNullOrWhiteSpace(stored.FileName) ||
            string.IsNullOrWhiteSpace(stored.Version) ||
            string.IsNullOrWhiteSpace(stored.UploadedBy))
            throw new InvalidDataException("Metadata phiên bản trên Drive thiếu trường bắt buộc.");

        NormalizeTargetPath(stored.TargetPath);
        if (StrictUtf8.GetByteCount(stored.Content) > LocalProjectFileStorage.MaximumContentSizeBytes)
            throw new InvalidDataException("Nội dung file trên Drive vượt quá giới hạn 1 MB.");
    }

    private sealed record StoredVersion(
        string FileName,
        string TargetPath,
        string Version,
        string UploadedBy,
        string Description,
        DateTime UploadedAt,
        string Content);
}

public sealed record ProjectDirectoryImportResult(
    int UploadedFileCount,
    int SkippedFileCount,
    IReadOnlyList<string> SkippedFiles);
