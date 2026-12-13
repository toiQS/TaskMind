using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Upload;
using Google.Apis.Util.Store;
using System.Text;
using System.IO;
using GDriveFile = Google.Apis.Drive.v3.Data.File;

namespace TaskMind.Apps.Utilities
{
    public interface IFileStorage
    {
        Task<string> GetOrCreateFolderAsync(string name, string? parentId = null, CancellationToken ct = default);
        Task<string> UploadAsync(string folderId, string fileName, Stream content, string contentType, CancellationToken ct = default);
        Task<IReadOnlyList<GoogleDriveFileInfo>> ListFilesAsync(string folderId, CancellationToken ct = default);
        Task<byte[]> DownloadFileContentAsync(string fileId, CancellationToken ct = default);
        Task DownloadFileAsync(string fileId, string pathSave, CancellationToken ct = default);
        Task DownloadFolderAsync(string folderId, string pathSave, int maxParallel = 4, CancellationToken ct = default);
    }

    public class GoogleDriveOptions
    {
        public string CredentialsPath { get; set; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TaskMind",
            "google-drive-service-account.json");
        public string SharedRootFolderId { get; set; } = string.Empty;
        public string ApplicationName { get; set; } = "TaskMind";


        // lấy dữ liệu được cấu hình trong môi trường
        public static GoogleDriveOptions FromEnvironment() => new()
        {
            CredentialsPath = Environment.GetEnvironmentVariable("TASKMIND_GOOGLE_DRIVE_CREDENTIALS")
                ?? new GoogleDriveOptions().CredentialsPath,
            SharedRootFolderId = Environment.GetEnvironmentVariable("TASKMIND_GOOGLE_DRIVE_ROOT_FOLDER_ID")
                ?? string.Empty
        };

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(CredentialsPath) &&
            File.Exists(CredentialsPath) &&
            !string.IsNullOrWhiteSpace(SharedRootFolderId);
    }

    public class GoogleDriveStorage : IFileStorage
    {
        private const string FolderMime = "application/vnd.google-apps.folder";
        private readonly GoogleDriveOptions _options;

        private readonly SemaphoreSlim _initLock = new(1, 1);
        private readonly SemaphoreSlim _folderLock = new(1, 1);
        private DriveService? _service;

        public GoogleDriveStorage(GoogleDriveOptions options) =>
            _options = options ?? throw new ArgumentNullException(nameof(options));

        public static GoogleDriveStorage Shared { get; } =
            new(GoogleDriveOptions.FromEnvironment());

        public Task<string> GetProjectEnvironmentFolderAsync(
            string role,
            Guid projectId,
            string environmentKey,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role);
            ArgumentException.ThrowIfNullOrWhiteSpace(environmentKey);
            if (projectId == Guid.Empty)
                throw new ArgumentException("Mã dự án không hợp lệ.", nameof(projectId));
            if (!_options.IsConfigured)
                throw new InvalidOperationException(
                    "Google Drive chưa được cấu hình. Hãy đặt TASKMIND_GOOGLE_DRIVE_CREDENTIALS và TASKMIND_GOOGLE_DRIVE_ROOT_FOLDER_ID.");

            return GetProjectEnvironmentFolderCoreAsync(role, projectId, environmentKey, ct);
        }

        public async Task<bool> IsProjectNameInUseAsync(
            string role,
            string projectName,
            Guid? excludingProjectId = null,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role);
            ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
            EnsureConfigured();

            var roleFolderId = await GetOrCreateFolderAsync(role, _options.SharedRootFolderId, ct);
            var service = await GetServiceAsync(ct);
            string? pageToken = null;
            do
            {
                var request = service.Files.List();
                request.Q =
                    $"mimeType = '{FolderMime}' and '{EscapeQueryValue(roleFolderId)}' in parents and trashed = false";
                request.Fields = "nextPageToken, files(id, description)";
                request.PageSize = 1000;
                request.PageToken = pageToken;
                request.SupportsAllDrives = true;
                request.IncludeItemsFromAllDrives = true;
                var response = await request.ExecuteAsync(ct);
                if (response.Files.Any(file =>
                        (!excludingProjectId.HasValue ||
                         file.Id != excludingProjectId.Value.ToString("N")) &&
                        string.Equals(file.Description?.Trim(), projectName.Trim(),
                            StringComparison.OrdinalIgnoreCase)))
                    return true;

                pageToken = response.NextPageToken;
            } while (!string.IsNullOrEmpty(pageToken));

            return false;
        }

        public async Task<string> EnsureProjectFolderAsync(
            string role,
            Guid projectId,
            string projectName,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
            ArgumentException.ThrowIfNullOrWhiteSpace(role);
            if (projectId == Guid.Empty)
                throw new ArgumentException("Mã dự án không hợp lệ.", nameof(projectId));
            var roleFolderId = await GetOrCreateRoleFolderAsync(role, ct);
            var service = await GetServiceAsync(ct);

            await _folderLock.WaitAsync(ct);
            try
            {
                var projectFolderName = projectId.ToString("N");
                var list = service.Files.List();
                list.Q =
                    $"mimeType = '{FolderMime}' and name = '{EscapeQueryValue(projectFolderName)}' and '{EscapeQueryValue(roleFolderId)}' in parents and trashed = false";
                list.Fields = "files(id, description)";
                list.PageSize = 1;
                list.SupportsAllDrives = true;
                list.IncludeItemsFromAllDrives = true;
                var existing = (await list.ExecuteAsync(ct)).Files.FirstOrDefault();
                if (existing is null)
                {
                    var create = service.Files.Create(new GDriveFile
                    {
                        Name = projectFolderName,
                        Description = projectName.Trim(),
                        MimeType = FolderMime,
                        Parents = [roleFolderId]
                    });
                    create.SupportsAllDrives = true;
                    return (await create.ExecuteAsync(ct)).Id;
                }

                if (!string.Equals(existing.Description, projectName.Trim(), StringComparison.Ordinal))
                {
                    var update = service.Files.Update(
                        new GDriveFile { Description = projectName.Trim() },
                        existing.Id);
                    update.SupportsAllDrives = true;
                    await update.ExecuteAsync(ct);
                }

                return existing.Id;
            }
            finally
            {
                _folderLock.Release();
            }
        }

        public async Task<string> GetProjectEnvironmentFolderAsync(
            string role,
            Guid projectId,
            string projectName,
            string environmentKey,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role);
            ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
            ArgumentException.ThrowIfNullOrWhiteSpace(environmentKey);
            if (projectId == Guid.Empty)
                throw new ArgumentException("Mã dự án không hợp lệ.", nameof(projectId));
            EnsureConfigured();

            var projectFolderId = await EnsureProjectFolderAsync(role, projectId, projectName, ct);
            return await GetOrCreateFolderAsync(environmentKey, projectFolderId, ct);
        }

        public async Task ValidateConnectionAsync(CancellationToken ct = default)
        {
            EnsureConfigured();

            var service = await GetServiceAsync(ct);
            var get = service.Files.Get(_options.SharedRootFolderId);
            get.SupportsAllDrives = true;
            var root = await get.ExecuteAsync(ct);
            if (root.MimeType != FolderMime)
                throw new InvalidOperationException("ID thư mục Drive gốc phải trỏ đến một thư mục.");
        }

        private async Task<string> GetOrCreateRoleFolderAsync(string role, CancellationToken ct)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role);
            EnsureConfigured();
            return await GetOrCreateFolderAsync(role, _options.SharedRootFolderId, ct);
        }

        private async Task<string> GetProjectEnvironmentFolderCoreAsync(
            string role,
            Guid projectId,
            string environmentKey,
            CancellationToken ct)
        {
            var roleFolderId = await GetOrCreateFolderAsync(role, _options.SharedRootFolderId, ct);
            var projectFolderId = await GetOrCreateFolderAsync(projectId.ToString("N"), roleFolderId, ct);
            return await GetOrCreateFolderAsync(environmentKey, projectFolderId, ct);
        }

        private void EnsureConfigured()
        {
            if (!_options.IsConfigured)
                throw new InvalidOperationException(
                    "Google Drive chưa được cấu hình. Hãy đặt TASKMIND_GOOGLE_DRIVE_CREDENTIALS và TASKMIND_GOOGLE_DRIVE_ROOT_FOLDER_ID.");
        }

        // Khởi tạo lười: lần đầu cần dùng mới đăng nhập
        private async Task<DriveService> GetServiceAsync(CancellationToken ct)
        {
            if (_service != null) return _service;

            await _initLock.WaitAsync(ct);
            try
            {
                if (_service != null) return _service;

                var credential = GoogleCredential
                    .FromFile(_options.CredentialsPath)
                    .CreateScoped(DriveService.Scope.Drive);

                _service = new DriveService(new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential,
                    ApplicationName = _options.ApplicationName
                });
                return _service;
            }
            finally
            {
                _initLock.Release();
            }
        }

        public async Task<string> GetOrCreateFolderAsync(string name, string? parentId = null, CancellationToken ct = default)
        {
            var service = await GetServiceAsync(ct);

            // Khóa để hai lần gọi song song không tạo trùng folder
            await _folderLock.WaitAsync(ct);
            try
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(name);
                var safeName = EscapeQueryValue(name);
                var q = $"mimeType = '{FolderMime}' and name = '{safeName}' and trashed = false";
                if (parentId != null)
                    q += $" and '{EscapeQueryValue(parentId)}' in parents";

                var list = service.Files.List();
                list.Q = q;
                list.Fields = "files(id)";
                list.PageSize = 1;
                list.SupportsAllDrives = true;
                list.IncludeItemsFromAllDrives = true;

                var result = await list.ExecuteAsync(ct);
                var existing = result.Files.FirstOrDefault();
                if (existing != null)
                    return existing.Id;

                var create = service.Files.Create(new GDriveFile
                {
                    Name = name,
                    MimeType = FolderMime,
                    Parents = parentId != null ? new List<string> { parentId } : null
                });
                create.SupportsAllDrives = true;
                var created = await create.ExecuteAsync(ct);

                return created.Id;
            }
            finally
            {
                _folderLock.Release();
            }
        }

        public async Task<string> UploadAsync(string folderId, string fileName, Stream content, string contentType, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(folderId);
            ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
            ArgumentNullException.ThrowIfNull(content);
            ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
            var service = await GetServiceAsync(ct);

            var request = service.Files.Create(
                new GDriveFile { Name = fileName, Parents = new List<string> { folderId } },
                content,
                contentType);
            request.Fields = "id";
            request.SupportsAllDrives = true;

            var progress = await request.UploadAsync(ct);
            if (progress.Status != UploadStatus.Completed)
                throw new InvalidOperationException($"Upload lỗi: {progress.Exception}");

            return request.ResponseBody.Id;
        }

        public async Task<IReadOnlyList<GoogleDriveFileInfo>> ListFilesAsync(
            string folderId,
            CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(folderId);
            var service = await GetServiceAsync(ct);
            var files = new List<GoogleDriveFileInfo>();
            string? pageToken = null;
            do
            {
                var request = service.Files.List();
                request.Q = $"'{EscapeQueryValue(folderId)}' in parents and trashed = false";
                request.Fields = "nextPageToken, files(id, name, mimeType)";
                request.PageSize = 1000;
                request.PageToken = pageToken;
                request.SupportsAllDrives = true;
                request.IncludeItemsFromAllDrives = true;
                var response = await request.ExecuteAsync(ct);
                files.AddRange(response.Files.Select(file =>
                    new GoogleDriveFileInfo(file.Id, file.Name, file.MimeType)));
                pageToken = response.NextPageToken;
            } while (!string.IsNullOrEmpty(pageToken));

            return files;
        }

        public async Task<byte[]> DownloadFileContentAsync(string fileId, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fileId);
            var service = await GetServiceAsync(ct);
            using var content = new MemoryStream();
            var request = service.Files.Get(fileId);
            request.SupportsAllDrives = true;
            var progress = await request.DownloadAsync(content, ct);
            if (progress.Status != Google.Apis.Download.DownloadStatus.Completed)
                throw new InvalidOperationException($"Download lỗi: {progress.Exception}");
            return content.ToArray();
        }

        public async Task DownloadFileAsync(string fileId, string pathSave, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(pathSave);
            var service = await GetServiceAsync(ct);

            // Tạo thư mục chứa file nếu chưa có
            var dir = Path.GetDirectoryName(pathSave);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var request = service.Files.Get(fileId);
            request.SupportsAllDrives = true;

            // Tải ra file tạm trước, xong mới đổi tên, tránh để lại file hỏng nếu lỗi giữa chừng
            var tempPath = pathSave + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
                {
                    var progress = await request.DownloadAsync(fs, ct);
                    if (progress.Status != Google.Apis.Download.DownloadStatus.Completed)
                        throw new InvalidOperationException($"Download lỗi: {progress.Exception}");
                }

                File.Move(tempPath, pathSave, overwrite: true);
            }
            catch
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
                throw;
            }
        }

        public async Task DownloadFolderAsync(string rootFolderId, string rootLocalDir, int maxParallel = 4, CancellationToken ct = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(rootFolderId);
            ArgumentException.ThrowIfNullOrWhiteSpace(rootLocalDir);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxParallel);
            var service = await GetServiceAsync(ct);
            using var throttle = new SemaphoreSlim(maxParallel);
            var downloads = new List<Task>();

            var queue = new Queue<(string FolderId, string LocalDir)>();
            queue.Enqueue((rootFolderId, rootLocalDir));

            while (queue.Count > 0)
            {
                var (folderId, localDir) = queue.Dequeue();
                EnsureNoPathTraversal(rootLocalDir, localDir);
                Directory.CreateDirectory(localDir);

                var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string? pageToken = null;

                do
                {
                    var list = service.Files.List();
                    list.Q = $"'{folderId}' in parents and trashed = false";
                    list.Fields = "nextPageToken, files(id, name, mimeType)";
                    list.PageSize = 100;
                    list.PageToken = pageToken;
                    list.SupportsAllDrives = true;
                    list.IncludeItemsFromAllDrives = true;

                    var result = await list.ExecuteAsync(ct);

                    foreach (var item in result.Files)
                    {
                        var name = MakeUniqueName(MakeSafeFileName(item.Name), usedNames);
                        var localPath = Path.Combine(localDir, name);
                        EnsureNoPathTraversal(rootLocalDir, localPath);

                        if (item.MimeType == FolderMime)
                        {
                            queue.Enqueue((item.Id, localPath));
                        }
                        else if (item.MimeType.StartsWith("application/vnd.google-apps."))
                        {
                            continue; // Docs/Sheets/Slides/shortcut: bỏ qua
                        }
                        else
                        {
                            var fileId = item.Id;
                            await throttle.WaitAsync(ct);
                            downloads.Add(Task.Run(async () =>
                            {
                                try { await DownloadFileAsync(fileId, localPath, ct); }
                                finally { throttle.Release(); }
                            }, ct));
                        }
                    }

                    pageToken = result.NextPageToken;
                } while (pageToken != null);
            }

            await Task.WhenAll(downloads);
        }

        // "a.txt" trùng thì thành "a (1).txt", "a (2).txt"...
        private static string MakeUniqueName(string name, HashSet<string> used)
        {
            if (used.Add(name)) return name;

            var stem = Path.GetFileNameWithoutExtension(name);
            var ext = Path.GetExtension(name);
            for (var i = 1; ; i++)
            {
                var candidate = $"{stem} ({i}){ext}";
                if (used.Add(candidate)) return candidate;
            }
        }

        private static string MakeSafeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            name = name.Trim().TrimEnd('.');
            if (name is "" or "." or "..")
                name = "_";
            if (Path.GetFileNameWithoutExtension(name) is "CON" or "PRN" or "AUX" or "NUL" ||
                System.Text.RegularExpressions.Regex.IsMatch(
                    Path.GetFileNameWithoutExtension(name),
                    @"^(COM|LPT)[1-9]$",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                name = "_" + name;
            return name;
        }

        private static string EscapeQueryValue(string value) =>
            value.Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("'", "\\'", StringComparison.Ordinal);

        private static void EnsureNoPathTraversal(string rootPath, string targetPath)
        {
            var root = Path.GetFullPath(rootPath);
            var target = Path.GetFullPath(targetPath);
            var rootPrefix = Path.EndsInDirectorySeparator(root)
                ? root
                : root + Path.DirectorySeparatorChar;
            if (!string.Equals(target, root, StringComparison.OrdinalIgnoreCase) &&
                !target.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Tên tệp trên Drive tạo đường dẫn nằm ngoài thư mục đích.");

            var current = target;
            while (!string.Equals(current, root, StringComparison.OrdinalIgnoreCase) &&
                   current.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
            {
                if ((Directory.Exists(current) || File.Exists(current)) &&
                    (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Không thể clone qua thư mục liên kết tượng trưng.");
                current = Path.GetDirectoryName(current);
            }
        }
    }

    public sealed record GoogleDriveFileInfo(string Id, string Name, string MimeType);
}