namespace TaskMind.ApplicationLayers.Features.Files;

/// <summary>Đường dẫn các tệp dùng chung.</summary>
internal static class FileSupport
{
    private const string FileName = "translations.json";

    /// <summary>Ưu tiên biến môi trường, sau đó tìm ngược lên từ thư mục đang chạy.</summary>
    public static string GetTranslationFile()
    {
        var configured = Environment.GetEnvironmentVariable("TASKMIND_TRANSLATION_FILE");
        if (!string.IsNullOrWhiteSpace(configured)) return configured;

        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            string[] candidates =
            [
                Path.Combine(dir.FullName, FileName),
                Path.Combine(dir.FullName, "TaskMind.APIs", FileName)
            ];
            var found = candidates.FirstOrDefault(File.Exists);
            if (found is not null) return found;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), FileName);
    }
}