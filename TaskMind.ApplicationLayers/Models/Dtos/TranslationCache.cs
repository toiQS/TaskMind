using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Features.Files;

namespace TaskMind.ApplicationLayers.Models.Dtos;

/// <summary>Đọc/ghi translations.json. Mọi handler dịch dùng chung một khóa để không ghi đè nhau.</summary>
internal static class TranslationCache
{
    private static readonly SemaphoreSlim FileLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // giữ nguyên chữ có dấu
    };

    /// <summary>Lỗi đọc cache thì coi như chưa có, không làm hỏng yêu cầu dịch.</summary>
    public static async Task<string?> TryGetAsync(string key, ILogger logger, CancellationToken cancellationToken)
    {
        await FileLock.WaitAsync(cancellationToken);
        try
        {
            var cache = await LoadAsync(FileSupport.GetTranslationFile(), cancellationToken);
            return cache.GetValueOrDefault(key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning(ex, "Không đọc được cache bản dịch.");
            return null;
        }
        finally { FileLock.Release(); }
    }

    /// <summary>File hỏng thì LoadAsync ném lỗi nên không bị ghi đè.</summary>
    public static async Task TrySetAsync(string key, string value, ILogger logger,
        CancellationToken cancellationToken)
    {
        await FileLock.WaitAsync(cancellationToken);
        try
        {
            var path = FileSupport.GetTranslationFile();
            var cache = await LoadAsync(path, cancellationToken);
            cache[key] = value;
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(cache, JsonOptions), cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning(ex, "Không ghi được cache bản dịch.");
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