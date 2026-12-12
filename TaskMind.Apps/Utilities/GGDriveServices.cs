using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Upload;
using Google.Apis.Util.Store;
using System.IO;
using GDriveFile = Google.Apis.Drive.v3.Data.File;

namespace TaskMind.Apps.Utilities
{
    public interface IFileStorage
    {
        Task<string> GetOrCreateFolderAsync(string name, string? parentId = null, CancellationToken ct = default);
        Task<string> UploadAsync(string folderId, string fileName, Stream content, string contentType, CancellationToken ct = default);
        Task DownloadFileAsync(string fileId, string pathSave, CancellationToken ct = default);
        Task DownloadFolderAsync(string folderId, string pathSave, int maxParallel = 4, CancellationToken ct = default);
    }

    public class GoogleDriveOptions
    {
        public string CredentialsPath { get; set; } = "credentials.json";
        public string TokenPath { get; set; } = "token.json";
        public string ApplicationName { get; set; } = "TaskMind";
    }

    public class GoogleDriveStorage : IFileStorage
    {
        private const string FolderMime = "application/vnd.google-apps.folder";

        private readonly GoogleDriveOptions _options;
        private readonly SemaphoreSlim _initLock = new(1, 1);
        private readonly SemaphoreSlim _folderLock = new(1, 1);
        private DriveService? _service;

        public GoogleDriveStorage(GoogleDriveOptions options) => _options = options;

        // Khởi tạo lười: lần đầu cần dùng mới đăng nhập
        private async Task<DriveService> GetServiceAsync(CancellationToken ct)
        {
            if (_service != null) return _service;

            await _initLock.WaitAsync(ct);
            try
            {
                if (_service != null) return _service;

                await using var stream = new FileStream(_options.CredentialsPath, FileMode.Open, FileAccess.Read);
                var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                    GoogleClientSecrets.FromStream(stream).Secrets,
                    new[] { DriveService.Scope.DriveFile },
                    "user",
                    ct,
                    new FileDataStore(_options.TokenPath, true));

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
                var safeName = name.Replace("\\", "\\\\").Replace("'", "\\'");
                var q = $"mimeType = '{FolderMime}' and name = '{safeName}' and trashed = false";
                if (parentId != null)
                    q += $" and '{parentId}' in parents";

                var list = service.Files.List();
                list.Q = q;
                list.Fields = "files(id)";
                list.PageSize = 1;

                var result = await list.ExecuteAsync(ct);
                var existing = result.Files.FirstOrDefault();
                if (existing != null)
                    return existing.Id;

                var created = await service.Files.Create(new GDriveFile
                {
                    Name = name,
                    MimeType = FolderMime,
                    Parents = parentId != null ? new List<string> { parentId } : null
                }).ExecuteAsync(ct);

                return created.Id;
            }
            finally
            {
                _folderLock.Release();
            }
        }

        public async Task<string> UploadAsync(string folderId, string fileName, Stream content, string contentType, CancellationToken ct = default)
        {
            var service = await GetServiceAsync(ct);

            var request = service.Files.Create(
                new GDriveFile { Name = fileName, Parents = new List<string> { folderId } },
                content,
                contentType);
            request.Fields = "id";

            var progress = await request.UploadAsync(ct);
            if (progress.Status != UploadStatus.Completed)
                throw new InvalidOperationException($"Upload lỗi: {progress.Exception}");

            return request.ResponseBody.Id;
        }

        public async Task DownloadFileAsync(string fileId, string pathSave, CancellationToken ct = default)
        {
            var service = await GetServiceAsync(ct);

            // Tạo thư mục chứa file nếu chưa có
            var dir = Path.GetDirectoryName(pathSave);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var request = service.Files.Get(fileId);

            // Tải ra file tạm trước, xong mới đổi tên, tránh để lại file hỏng nếu lỗi giữa chừng
            var tempPath = pathSave + ".tmp";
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
            var service = await GetServiceAsync(ct);
            var throttle = new SemaphoreSlim(maxParallel);
            var downloads = new List<Task>();

            var queue = new Queue<(string FolderId, string LocalDir)>();
            queue.Enqueue((rootFolderId, rootLocalDir));

            while (queue.Count > 0)
            {
                var (folderId, localDir) = queue.Dequeue();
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

                    var result = await list.ExecuteAsync(ct);

                    foreach (var item in result.Files)
                    {
                        var name = MakeUniqueName(MakeSafeFileName(item.Name), usedNames);
                        var localPath = Path.Combine(localDir, name);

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
            return name;
        }
    }
}