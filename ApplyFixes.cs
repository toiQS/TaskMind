// Chạy tại thư mục chứa file .slnx:  dotnet run ApplyFixes.cs
// Sửa lỗi build theo model hiện tại và thêm ILogger. Có đoạn không khớp thì không ghi file nào.
#:property PublishAot=false
using System.Text;
using System.Text.RegularExpressions;

const string App = "TaskMind.ApplicationLayers/";
const string Dtos = App + "Models/Dtos/";
const string Requests = App + "Models/Requests/";
const string Auths = App + "Features/Services/Auths/";
const string SupportFile = App + "Features/Files/FileSupport.cs";

var output = new Dictionary<string, string>();
var errors = new List<string>();

if (File.Exists(SupportFile))
{
    Console.WriteLine($"{SupportFile} đã tồn tại (đã áp dụng trước đó?). Chưa ghi file nào.");
    return 1;
}

void Edit(string path, string oldText, string newText)
{
    if (!output.TryGetValue(path, out var text)) text = File.ReadAllText(path);
    var regex = new Regex(string.Join(@"\s+",
        oldText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape)));
    var count = regex.Matches(text).Count;
    if (count != 1) { errors.Add($"{path}: tìm thấy {count} chỗ cho \"{oldText.Trim()}\""); return; }
    var newLine = text.Contains("\r\n") ? "\r\n" : "\n";
    var replacement = newText.Replace("\r\n", "\n").Replace("\n", newLine);
    output[path] = regex.Replace(text, _ => replacement);
}

// ================= Domain =================
Edit("TaskMind.DomainLayers/Entities/Company.cs",
    "internal bool CanRecruit(Guid userId) => CanManageHr(userId) || Holds(userId, HRPosition.RecruitmentSpecialist);",
    """
    internal bool CanRecruit(Guid userId) =>
                CanManageHr(userId) || Holds(userId, HRPosition.RecruitmentSpecialist);

            /// <summary>Cho tầng Application hỏi quyền tuyển dụng. Cần load Members và Departments.</summary>
            public bool CanUserRecruit(Guid userId) => CanRecruit(userId);
    """);

// ================= Requests =================
// Model hiện tại không có sổ tài chính và quy trình quản trị nên bỏ 2 request mồ côi.
Edit(Requests + "CompanyRequests.cs", """
    #region Create
    public sealed record CreateCompanyFinancialEntryRequest(
        FinancialEntryType EntryType,
        string Category,
        string Description,
        decimal Amount,
        string Currency,
        DateTimeOffset? OccurredAtUtc);
    #endregion
    """, "");
Edit(Requests + "AdminRequests.cs",
    "public sealed record AdminWorkflowDecisionRequest(AdminWorkflowStatus Status, string Reason);", "");

// Vai trò phòng ban = loại phòng + mã vị trí (DepartmentPositions.ToPosition).
Edit(Requests + "OrganizationRequests.cs", "using System.Text.Json.Serialization;", """
using System.Text.Json.Serialization;
using TaskMind.DomainLayers.Enums;
""");
Edit(Requests + "OrganizationRequests.cs", "StaffDepartmentRole DepartmentRole);", """
DepartmentType Department,
    int PositionCode);
""");

// ================= File dịch =================
output[SupportFile] = """"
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
"""";

output[Dtos + "TranslationCache.cs"] = """"
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Features.Files;

namespace TaskMind.ApplicationLayers.Features.Oauths;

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
"""";

output[Dtos + "TranslateQuery.cs"] = """"
using System.Text.Json;
using System.Text.RegularExpressions;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Oauths;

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
"""";

var myMemory = Dtos + "TranslateMyMemoryQuery.cs";
Edit(myMemory, "using MediatR; using TaskMind.ApplicationLayer.Commons;", """
using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.DomainLayers.Commons;
""");
Edit(myMemory, "namespace TaskMind.ApplicationLayer.Features.Oauths",
    "namespace TaskMind.ApplicationLayers.Features.Oauths");
Edit(myMemory,
    "public class TranslateMyMemoryQueryHandler : IRequestHandler<TranslateMyMemoryQuery, ServiceResult<List<string>>>",
    """
    public class TranslateMyMemoryQueryHandler(ILogger<TranslateMyMemoryQueryHandler> logger)
            : IRequestHandler<TranslateMyMemoryQuery, ServiceResult<List<string>>>
    """);
Edit(myMemory, "await TranslationCache.GetAsync(request.CacheKey, cancellationToken);",
    "await TranslationCache.TryGetAsync(request.CacheKey, logger, cancellationToken);");
Edit(myMemory, """return Fail("MyMemory daily quota finished.");""", """
{
                        logger.LogWarning("MyMemory đã hết hạn mức trong ngày.");
                        return Fail("MyMemory daily quota finished.");
                    }
""");
Edit(myMemory, """return Fail($"Translate failed: {ex.Message}");""", """
logger.LogError(ex, "Lỗi khi gọi MyMemory.");
                return Fail("Translate failed.");
""");
Edit(myMemory, "await TranslationCache.SetAsync(request.CacheKey, translated, cancellationToken);",
    "await TranslationCache.TrySetAsync(request.CacheKey, translated, logger, cancellationToken);");

output[Dtos + "ReadCredentialCommand.cs"] = """"
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Oauths;

public class ReadCredentialCommand(List<InputCredential> credentials) : IRequest<ServiceResult>
{
    public List<InputCredential> Credentials { get; } = credentials;
}

public class ReadCredentialCommandHandler(ILogger<ReadCredentialCommandHandler> logger)
    : IRequestHandler<ReadCredentialCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(ReadCredentialCommand request, CancellationToken cancellationToken)
    {
        var loaded = new Dictionary<string, string>();

        foreach (var credential in request.Credentials)
        {
            var name = GetVariableName(credential.Type);
            if (name is null) return ServiceResult.Failure("Loại thông tin xác thực không được hỗ trợ.");
            try
            {
                loaded[name] = await File.ReadAllTextAsync(credential.Path, Encoding.UTF8, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                logger.LogError(ex, "Không đọc được tệp xác thực {CredentialType}.", credential.Type);
                return ServiceResult.Error("Không đọc được tệp xác thực.");
            }
        }

        // Chỉ gán sau khi đọc đủ mọi tệp, tránh cập nhật dở dang.
        foreach (var (name, value) in loaded)
            Environment.SetEnvironmentVariable(name, value);

        logger.LogInformation("Đã nạp {Count} thông tin xác thực.", loaded.Count);
        return ServiceResult.Success();
    }

    private static string? GetVariableName(CredentialType type) => type switch
    {
        CredentialType.Drive => "TASKMIND_GOOGLE_DRIVE_CREDENTIALS",
        CredentialType.Translate => "TASKMIND_GOOGLE_TRANSLATE_CREDENTIALS",
        CredentialType.Gmail => "TASKMIND_GOOGLE_GMAIL_CREDENTIALS",
        _ => null
    };
}
"""";

// ================= Auth (không log mật khẩu, token, email) =================
var support = Auths + "LoginCommandSupport.cs";
Edit(support, "using Microsoft.EntityFrameworkCore;", """
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
""");
Edit(support, "private readonly ILoginSelectionTokenService _selectionTokenService;", """
private readonly ILoginSelectionTokenService _selectionTokenService;
    private readonly ILogger<LoginHandler> _logger;
""");
Edit(support, "ILoginSelectionTokenService selectionTokenService)", """
ILoginSelectionTokenService selectionTokenService,
        ILogger<LoginHandler> logger)
""");
Edit(support, "_selectionTokenService = selectionTokenService;", """
_selectionTokenService = selectionTokenService;
        _logger = logger;
""");
Edit(support, """
    if (!issued.IsSuccess)
                return ServiceResult<LoginResultDto>.Error("Không thể tạo phiên đăng nhập.");
    """, """
    if (!issued.IsSuccess)
            {
                _logger.LogError("Không cấp được refresh token cho {AccountId}: {Reason}", account.Id, issued.Message);
                return ServiceResult<LoginResultDto>.Error("Không thể tạo phiên đăng nhập.");
            }
    """);
Edit(support, """
    catch (DbUpdateConcurrencyException)
    {
    """, """
    catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Xung đột khi tạo phiên cho {AccountId}.", account.Id);
    """);

var login = Auths + "LoginCommand.cs";
Edit(login, "using Microsoft.EntityFrameworkCore;", """
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
""");
Edit(login, """
    if (account is null || !AuthRules.PasswordMatches(command.Password, account.Security.PasswordHash))
                return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);
    """, """
    if (account is null || !AuthRules.PasswordMatches(command.Password, account.Security.PasswordHash))
            {
                _logger.LogWarning("Đăng nhập thất bại, AccountId: {AccountId}.", account?.Id);
                return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);
            }
    """);

var select = Auths + "SelectLoginRoleCommand.cs";
Edit(select, "using Microsoft.EntityFrameworkCore;", """
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
""");
Edit(select, """
    if (!current.Contains(workspace))
                return ServiceResult<LoginResultDto>.Forbidden("Bạn không còn quyền vào không gian làm việc này.");
    """, """
    if (!current.Contains(workspace))
            {
                _logger.LogWarning("{AccountId} không còn quyền vào không gian {Workspace}.", account.Id, workspace.Kind);
                return ServiceResult<LoginResultDto>.Forbidden("Bạn không còn quyền vào không gian làm việc này.");
            }
    """);

var logout = Auths + "LogoutCommand.cs";
Edit(logout, "using Microsoft.EntityFrameworkCore;", """
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
""");
Edit(logout,
    "public sealed class LogoutHandler(IApplicationDbContext dbContext) : IRequestHandler<LogoutCommand, ServiceResult>",
    """
    public sealed class LogoutHandler(IApplicationDbContext dbContext, ILogger<LogoutHandler> logger)
        : IRequestHandler<LogoutCommand, ServiceResult>
    """);
Edit(logout, "catch (DbUpdateConcurrencyException) {", """
catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Xung đột khi đăng xuất {AccountId}.", command.AccountId);
""");

var register = Auths + "RegisterCommand.cs";
Edit(register, "using Microsoft.EntityFrameworkCore;", """
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
""");
Edit(register, "IEmailSender emailSender) :", """
IEmailSender emailSender,
    ILogger<RegisterHandler> logger) :
""");
Edit(register, """
    if (!await emailSender.SendAsync(email, "Xác minh tài khoản TaskMind", body, cancellationToken))
                return ServiceResult<RegisteredAccountDto>.Error(
                    "Không gửi được email xác minh. Vui lòng đăng ký lại sau.");
    """, """
    if (!await emailSender.SendAsync(email, "Xác minh tài khoản TaskMind", body, cancellationToken))
            {
                logger.LogError("Không gửi được email xác minh cho {AccountId}.", user.Id);
                return ServiceResult<RegisteredAccountDto>.Error(
                    "Không gửi được email xác minh. Vui lòng đăng ký lại sau.");
            }
    """);
Edit(register, "await transaction.CommitAsync(cancellationToken);", """
await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Đã đăng ký tài khoản {AccountId}.", user.Id);
""");

// ================= API =================
var handler = "TaskMind.APIs/ConcurrencyExceptionHandler.cs";
Edit(handler, "public sealed class ConcurrencyExceptionHandler : IExceptionHandler",
    """
    public sealed class ConcurrencyExceptionHandler(ILogger<ConcurrencyExceptionHandler> logger)
        : IExceptionHandler
    """);
Edit(handler, "context.Response.StatusCode = StatusCodes.Status409Conflict;", """
logger.LogWarning(exception, "Xung đột dữ liệu tại {Path}.", context.Request.Path.Value);
        context.Response.StatusCode = StatusCodes.Status409Conflict;
""");

if (errors.Count > 0)
{
    errors.ForEach(Console.WriteLine);
    Console.WriteLine("Chưa ghi file nào.");
    return 1;
}
foreach (var (path, text) in output)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, text, new UTF8Encoding(true));
}
Console.WriteLine($"Đã ghi {output.Count} file.");
return 0;
