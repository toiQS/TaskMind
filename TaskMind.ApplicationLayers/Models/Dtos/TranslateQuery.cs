using System.Text.Json;
using System.Text.RegularExpressions;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Models.Dtos;

public class TranslateQuery(string text, string? sourceLanguage = null, string? cacheKey = null)
    : IRequest<ServiceResult<List<string>>>
{
    public string Text { get; } = text;
    public string? SourceLanguage { get; } = sourceLanguage;
    public string CacheKey { get; } = cacheKey ?? text;
}

public class TranslateQueryHandler(ILogger<TranslateQueryHandler> logger)
    : IRequestHandler<TranslateQuery, ServiceResult<List<string>>>
{
    private const string ApiUrl = "https://translation.googleapis.com/language/translate/v2";
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(15) };

    public async Task<ServiceResult<List<string>>> Handle(TranslateQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return Fail("Text is empty.");

        var cached = await TranslationCache.TryGetAsync(request.CacheKey, logger, cancellationToken);
        if (cached is not null) return Ok(cached);

        var apiKey = Environment.GetEnvironmentVariable("TASKMIND_GOOGLE_TRANSLATE_CREDENTIALS")?.Trim();
        if (string.IsNullOrEmpty(apiKey))
        {
            logger.LogError("Chưa cấu hình khóa Google Translate.");
            return Fail("Google Translate credentials not found in environment variables.");
        }

        var parameters = new Dictionary<string, string>
        {
            ["q"] = FormatString(request.Text),
            ["target"] = "vi",
            ["format"] = "text"
        };
        if (!string.IsNullOrWhiteSpace(request.SourceLanguage))
            parameters["source"] = request.SourceLanguage;

        string translated;
        try
        {
            // Không log URL vì có chứa API key.
            using var response = await HttpClient.PostAsync($"{ApiUrl}?key={Uri.EscapeDataString(apiKey)}",
                new FormUrlEncodedContent(parameters), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Google Translate trả về {StatusCode}.", (int)response.StatusCode);
                return Fail($"Translate failed: {(int)response.StatusCode}");
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            translated = document.RootElement.GetProperty("data").GetProperty("translations")[0]
                .GetProperty("translatedText").GetString() ?? string.Empty;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException
                                   || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(ex, "Lỗi khi gọi Google Translate.");
            return Fail("Translate failed.");
        }

        if (translated.Length == 0) return Fail("Translate returned an empty result.");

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