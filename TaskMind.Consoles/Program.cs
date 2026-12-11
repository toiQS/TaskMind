using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Upload;
using Google.Apis.Util.Store;
using DriveFile = Google.Apis.Drive.v3.Data.File;

namespace TaskMind.Consoles
{

    public class Program
    {

        public static async Task Main()
        {
            string[] scopes = { DriveService.Scope.DriveFile };

            using var stream = new FileStream("credentials.json", FileMode.Open, FileAccess.Read);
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

            // 2. Tạo thư mục gốc
            var folder = await service.Files.Create(new DriveFile
            {
                Name = "TaskMind",
                MimeType = "application/vnd.google-apps.folder"
            }).ExecuteAsync();
            Console.WriteLine($"Folder: {folder.Id}");
        }
    }
}
