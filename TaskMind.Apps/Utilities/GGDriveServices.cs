using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Documents;

namespace TaskMind.Apps.Utilities
{
    public class GGDriveServices
    {
        public async Task<DriveService> CreateServiceAsync()
        {
            string[] scopes = { DriveService.Scope.Drive }; // hoặc DriveService.Scope.DriveFile (hẹp hơn, an toàn hơn)

            using var stream = new FileStream("credentials.json", FileMode.Open, FileAccess.Read);
            var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                GoogleClientSecrets.FromStream(stream).Secrets,
                scopes,
                "user",
                CancellationToken.None,
                new FileDataStore("token.json", true)); // lưu token để lần sau không phải đăng nhập lại

            return new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "TaskMind"
            });


        }

        // demo phương thức tải lên tệp tin
        public async Task UploadFileAsync(string filePath, string mimeType)
        {
            var service = await CreateServiceAsync();
            var fileMetadata = new Google.Apis.Drive.v3.Data.File()
            {
                Name = Path.GetFileName(filePath)
            };
            using var stream = new FileStream(filePath, FileMode.Open);
            var request = service.Files.Create(fileMetadata, stream, mimeType);
            request.Fields = "id";
            await request.UploadAsync();
        }

        // demo phương thức tải xuống tệp tin
        public async Task DownloadFileAsync(string fileId, string savePath)
        {
            var service = await CreateServiceAsync();
            var request = service.Files.Get(fileId);
            using var stream = new FileStream(savePath, FileMode.Create);
            await request.DownloadAsync(stream);
        }

        // demo phương thức tải lên thư mục
        public async Task UploadFolderAsync(string folderPath)
        {
            var service = await CreateServiceAsync();
            var folderMetadata = new Google.Apis.Drive.v3.Data.File()
            {
                Name = Path.GetFileName(folderPath),
                MimeType = "application/vnd.google-apps.folder"
            };
            var request = service.Files.Create(folderMetadata);
            request.Fields = "id";
            var folder = await request.ExecuteAsync();
            foreach (var file in Directory.GetFiles(folderPath))
            {
                await UploadFileAsync(file, "application/octet-stream");
            }
        }

        // demo phương thức tải xuống thư mục
        public async Task DownloadFolderAsync(string folderId, string savePath)
        {
            var service = await CreateServiceAsync();
            var request = service.Files.List();
            request.Q = $"'{folderId}' in parents";
            var result = await request.ExecuteAsync();
            foreach (var file in result.Files)
            {
                if (file.MimeType == "application/vnd.google-apps.folder")
                {
                    Directory.CreateDirectory(Path.Combine(savePath, file.Name));
                    await DownloadFolderAsync(file.Id, Path.Combine(savePath, file.Name));
                }
                else
                {
                    await DownloadFileAsync(file.Id, Path.Combine(savePath, file.Name));
                }
            }
        }
    }
}
