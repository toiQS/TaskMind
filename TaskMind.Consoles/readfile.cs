using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Upload;
using Google.Apis.Util.Store;
using DriveFile = Google.Apis.Drive.v3.Data.File;

namespace TaskMind.Consoles
{
    public class readfile
    {
        private const string FolderMime = "application/vnd.google-apps.folder";

        public static async Task Main()
        {
            string[] scopes = { DriveService.Scope.DriveFile };

            using var stream = new FileStream(
                @"D:\Coding\TaskMind\TaskMind.Consoles\credentials.json",
                FileMode.Open,
                FileAccess.Read);

            var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                GoogleClientSecrets.FromStream(stream).Secrets,
                scopes,
                "user",
                CancellationToken.None,
                new FileDataStore("token.json", true));

            var service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "TaskMind"
            });

            // 1. Tìm thư mục gốc, chưa có thì tạo
            var rootId = await GetOrCreateFolderAsync(service, "TaskMind");
            Console.WriteLine($"Folder TaskMind: {rootId}");

            // 2. Thư mục con cho một task (mock)
            var taskFolderId = await GetOrCreateFolderAsync(service, "Task-1", rootId);
            Console.WriteLine($"Folder Task-1: {taskFolderId}");

            // 3. Upload file mock vào thư mục task
            var fileId = await UploadTextAsync(
                service,
                taskFolderId,
                "task-1-notes.txt",
                "Tài liệu mock cho task #1");
            Console.WriteLine($"Uploaded file: {fileId}");

            // 4. Liệt kê file trong thư mục task
            await ListFolderAsync(service, taskFolderId);
        }

        /// <summary>
        /// Tìm thư mục theo tên (và thư mục cha nếu có). Chưa có thì tạo mới.
        /// </summary>
        private static async Task<string> GetOrCreateFolderAsync(
            DriveService service, string name, string? parentId = null)
        {
            var safeName = name.Replace("\\", "\\\\").Replace("'", "\\'");

            var q = $"mimeType = '{FolderMime}' and name = '{safeName}' and trashed = false";
            if (parentId != null)
                q += $" and '{parentId}' in parents";

            var list = service.Files.List();
            list.Q = q;
            list.Fields = "files(id, name)";
            list.PageSize = 1;

            var result = await list.ExecuteAsync();
            var existing = result.Files.FirstOrDefault();
            if (existing != null)
                return existing.Id;

            var meta = new DriveFile
            {
                Name = name,
                MimeType = FolderMime,
                Parents = parentId != null ? new List<string> { parentId } : null
            };

            var created = await service.Files.Create(meta).ExecuteAsync();
            return created.Id;
        }

        /// <summary>
        /// Upload một file text vào thư mục chỉ định, trả về file ID.
        /// </summary>
        private static async Task<string> UploadTextAsync(
            DriveService service, string folderId, string fileName, string content)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(content);
            using var ms = new MemoryStream(bytes);

            var request = service.Files.Create(
                new DriveFile
                {
                    Name = fileName,
                    Parents = new List<string> { folderId }
                },
                ms,
                "text/plain");
            request.Fields = "id, name";

            var progress = await request.UploadAsync();
            if (progress.Status != UploadStatus.Completed)
                throw new InvalidOperationException($"Upload lỗi: {progress.Exception}");

            return request.ResponseBody.Id;
        }

        /// <summary>
        /// In danh sách file trong một thư mục.
        /// </summary>
        private static async Task ListFolderAsync(DriveService service, string folderId)
        {
            var list = service.Files.List();
            list.Q = $"'{folderId}' in parents and trashed = false";
            list.Fields = "files(id, name, mimeType)";

            var result = await list.ExecuteAsync();
            Console.WriteLine("Danh sách file:");
            foreach (var f in result.Files)
                Console.WriteLine($"- {f.Name} [{f.MimeType}] ({f.Id})");
        }
    }
}