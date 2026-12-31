using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Models.Dtos
{
    public class TranslateMyMemoryQuery(string text, string? sourceLanguage = null, string? cacheKey = null)
        : IRequest<ServiceResult<List<string>>>
    {
        public string Text { get; } = text;
        public string? SourceLanguage { get; } = sourceLanguage;
        public string CacheKey { get; } = cacheKey ?? text;
    }

    public class TranslateMyMemoryQueryHandler(ILogger<TranslateMyMemoryQueryHandler> logger)
        : IRequestHandler<TranslateMyMemoryQuery, ServiceResult<List<string>>>
    {
        private const string ApiUrl = "https://api.mymemory.translated.net/get";
        private const int MaxQueryBytes = 500; // giới hạn của MyMemory cho tham số q
        private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(15) };

        public async Task<ServiceResult<List<string>>> Handle(TranslateMyMemoryQuery request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
                return Fail("Text is empty.");

            // 1. Đã dịch rồi thì trả về luôn
            var cached = await TranslationCache.TryGetAsync(request.CacheKey, logger, cancellationToken);
            if (cached is not null)
                return Ok(cached);

            // 2. Gọi MyMemory (không cần API key)
            var text = FormatString(request.Text);
            if (Encoding.UTF8.GetByteCount(text) > MaxQueryBytes)
                return Fail($"Text is longer than {MaxQueryBytes} bytes.");

            var source = string.IsNullOrWhiteSpace(request.SourceLanguage) ? "Autodetect" : request.SourceLanguage;
            var url = $"{ApiUrl}?q={Uri.EscapeDataString(text)}&langpair={Uri.EscapeDataString($"{source}|vi")}";

            // Tùy chọn: khai báo email để được hạn mức cao hơn
            var email = Environment.GetEnvironmentVariable("TASKMIND_MYMEMORY_EMAIL")?.Trim();
            if (!string.IsNullOrEmpty(email))
                url += $"&de={Uri.EscapeDataString(email)}";

            string translated;
            try
            {
                using var response = await HttpClient.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return Fail($"Translate failed: {(int)response.StatusCode}");

                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                var root = document.RootElement;

                // MyMemory có thể trả HTTP 200 nhưng báo lỗi trong JSON,
                // responseStatus lúc là số, lúc là chuỗi. Không được lưu cache trong trường hợp này.
                if (root.TryGetProperty("quotaFinished", out var quota) && quota.ValueKind == JsonValueKind.True)
                    {
                        logger.LogWarning("MyMemory đã hết hạn mức trong ngày.");
                        return Fail("MyMemory daily quota finished.");
                    }

                var status = root.GetProperty("responseStatus").ToString();
                if (status != "200")
                {
                    var details = root.TryGetProperty("responseDetails", out var d) ? d.ToString() : "";
                    return Fail($"Translate failed: {status} {details}".Trim());
                }

                translated = WebUtility.HtmlDecode(
                    root.GetProperty("responseData").GetProperty("translatedText").GetString() ?? "").Trim();
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException
                                       || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                logger.LogError(ex, "Lỗi khi gọi MyMemory.");
                return Fail("Translate failed.");
            }

            if (translated.Length == 0)
                return Fail("Translate returned an empty result.");

            // 3. Ghi vào file JSON
            await TranslationCache.TrySetAsync(request.CacheKey, translated, logger, cancellationToken);
            return Ok(translated);
        }

        private static ServiceResult<List<string>> Ok(string value) =>
            ServiceResult<List<string>>.Success(new List<string> { value });

        private static ServiceResult<List<string>> Fail(string message) =>
            ServiceResult<List<string>>.Failure(message);

        // ThisIsMyHome -> This Is My Home
        private static string FormatString(string input) =>
            Regex.Replace(input.Replace('_', ' '), @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
    }
}