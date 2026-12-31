using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Files;

namespace TaskMind.ApplicationLayer.Features.Oauths
{
    public class TranslateQuery(string text, string? sourceLanguage = null, string? cacheKey = null) : IRequest<ServiceResult<List<string>>>
    {
        public string Text { get; } = text;
        public string? SourceLanguage { get; } = sourceLanguage;
        public string CacheKey { get; } = cacheKey ?? text;
    }

    public class TranslateQueryHandler : IRequestHandler<TranslateQuery, ServiceResult<List<string>>>
    {
        private const string ApiUrl = "https://translation.googleapis.com/language/translate/v2";
        private static readonly HttpClient HttpClient = new();
        private static readonly SemaphoreSlim FileLock = new(1, 1);
        private readonly string FilePath = FileSupport.GetTranslationFile();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // giữ nguyên chữ có dấu
        };

        public async Task<ServiceResult<List<string>>> Handle(TranslateQuery request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
                return ServiceResult<List<string>>.Failure("Text is empty.");

            // 1. Đã dịch rồi thì trả về luôn
            await FileLock.WaitAsync(cancellationToken);
            try
            {
                var cache = await LoadAsync(cancellationToken);
                if (cache.TryGetValue(request.CacheKey, out var cached))
                    return ServiceResult<List<string>>.Success(new List<string> { cached });
            }
            finally { FileLock.Release(); }

            // 2. Gọi Google Translate
            var apiKey = Environment.GetEnvironmentVariable("TASKMIND_GOOGLE_TRANSLATE_CREDENTIALS")?.Trim();
            if (string.IsNullOrEmpty(apiKey))
                return ServiceResult<List<string>>.Failure("Google Translate credentials not found in environment variables.");

            var parameters = new Dictionary<string, string>
            {
                ["q"] = FormatString(request.Text),
                ["target"] = "vi",
                ["format"] = "text"
            };
            if (!string.IsNullOrWhiteSpace(request.SourceLanguage))
                parameters["source"] = request.SourceLanguage;

            using var response = await HttpClient.PostAsync(
                $"{ApiUrl}?key={Uri.EscapeDataString(apiKey)}",
                new FormUrlEncodedContent(parameters),
                cancellationToken);

            if (!response.IsSuccessStatusCode)
                return ServiceResult<List<string>>.Failure($"Translate failed: {(int)response.StatusCode}");

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var translated = document.RootElement
                .GetProperty("data")
                .GetProperty("translations")[0]
                .GetProperty("translatedText")
                .GetString() ?? string.Empty;

            // 3. Ghi vào file JSON
            await FileLock.WaitAsync(cancellationToken);
            try
            {
                var cache = await LoadAsync(cancellationToken);
                cache[request.CacheKey] = translated;
                await File.WriteAllTextAsync(FilePath, JsonSerializer.Serialize(cache, JsonOptions), cancellationToken);
            }
            finally { FileLock.Release(); }

            return ServiceResult<List<string>>.Success(new List<string> { translated });
        }

        private async Task<Dictionary<string, string>> LoadAsync(CancellationToken cancellationToken)
        {
            if (!File.Exists(FilePath)) return new();

            var json = await File.ReadAllTextAsync(FilePath, cancellationToken);
            return string.IsNullOrWhiteSpace(json)
                ? new()
                : JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
        }

        // ThisIsMyHome -> This Is My Home
        private static string FormatString(string input) =>
            Regex.Replace(input.Replace('_', ' '), @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
    }
}