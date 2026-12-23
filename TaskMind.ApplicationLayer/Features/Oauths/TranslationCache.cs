using System.Text.Encodings.Web;
using System.Text.Json;
using TaskMind.ApplicationLayer.Features.Files;

namespace TaskMind.ApplicationLayer.Features.Oauths
{
    /// <summary>
    /// Đọc/ghi translations.json. Mọi handler dịch phải dùng chung lớp này
    /// để chỉ có một khóa (lock), tránh ghi đè lên nhau.
    /// </summary>
    internal static class TranslationCache
    {
        private static readonly SemaphoreSlim FileLock = new(1, 1);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // giữ nguyên chữ có dấu
        };

        public static async Task<string?> GetAsync(string key, CancellationToken cancellationToken)
        {
            await FileLock.WaitAsync(cancellationToken);
            try
            {
                var cache = await LoadAsync(FileSupport.GetTranslationFile(), cancellationToken);
                return cache.GetValueOrDefault(key);
            }
            finally { FileLock.Release(); }
        }

        public static async Task SetAsync(string key, string value, CancellationToken cancellationToken)
        {
            await FileLock.WaitAsync(cancellationToken);
            try
            {
                var path = FileSupport.GetTranslationFile();
                var cache = await LoadAsync(path, cancellationToken);
                cache[key] = value;
                await File.WriteAllTextAsync(path, JsonSerializer.Serialize(cache, JsonOptions), cancellationToken);
            }
            finally { FileLock.Release(); }
        }

        private static async Task<Dictionary<string, string>> LoadAsync(string path, CancellationToken cancellationToken)
        {
            if (!File.Exists(path)) return new();

            var json = await File.ReadAllTextAsync(path, cancellationToken);
            return string.IsNullOrWhiteSpace(json)
                ? new()
                : JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
        }
    }
}