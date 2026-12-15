using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Services;

public sealed class TaskMindApiClient
{
    private const string DefaultBaseAddress = "https://localhost:7254/api/v1/";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };
    private static readonly HttpClient Http = new();
    private static readonly LocalStorage<StoredApiSession> SessionStorage = new("api-session");
    private static readonly SemaphoreSlim RefreshLock = new(1, 1);
    private static StoredApiSession? _session = SessionStorage.Load();

    public static TaskMindApiClient Shared { get; } = new();

    private TaskMindApiClient()
    {
        var configuredAddress = Environment.GetEnvironmentVariable("TASKMIND_API_BASE_URL");
        var baseAddress = string.IsNullOrWhiteSpace(configuredAddress)
            ? DefaultBaseAddress
            : configuredAddress;
        if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out var address) ||
            address.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("TASKMIND_API_BASE_URL phải là URL HTTP hoặc HTTPS hợp lệ.");

        Http.BaseAddress = address.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
            ? address
            : new Uri(address.AbsoluteUri + "/", UriKind.Absolute);
    }

    public async Task<LoginStepResponse> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<LoginStepResponse>(
            HttpMethod.Post,
            "auth/login",
            new LoginRequest(email, password),
            cancellationToken);
        return result ?? throw new TaskMindApiException("API đăng nhập không trả về dữ liệu.");
    }

    public async Task<LoginResultResponse> SelectRoleAsync(
        string selectionToken,
        string role,
        CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<LoginResultResponse>(
            HttpMethod.Post,
            "auth/login/roles",
            new SelectRoleRequest(selectionToken, role),
            cancellationToken);
        return result ?? throw new TaskMindApiException("API chọn vai trò không trả về dữ liệu.");
    }

    public async Task<LoginResultResponse?> TryRestoreSessionAsync(
        CancellationToken cancellationToken = default)
    {
        if (_session is null)
            return null;

        await EnsureValidSessionAsync(cancellationToken);
        var session = _session ??
            throw new TaskMindApiException("Phiên đăng nhập đã hết hạn.", HttpStatusCode.Unauthorized);
        return new LoginResultResponse(
            session.AccountId,
            session.Email,
            string.Empty,
            session.Role,
            session.AccessToken,
            session.AccessTokenExpiresAtUtc,
            session.RefreshToken,
            session.RefreshTokenExpiresAtUtc,
            session.OrganizationId);
    }

    public void SetSession(LoginResultResponse login, bool rememberMe)
    {
        ArgumentNullException.ThrowIfNull(login);
        if (string.IsNullOrWhiteSpace(login.AccessToken) ||
            string.IsNullOrWhiteSpace(login.RefreshToken) ||
            string.IsNullOrWhiteSpace(login.Role))
            throw new TaskMindApiException("API đăng nhập trả về thông tin phiên không hợp lệ.");

        _session = new StoredApiSession(
            login.AccountId,
            login.Email,
            login.Role,
            login.AccessToken,
            login.AccessTokenExpiresAtUtc,
            login.RefreshToken,
            login.RefreshTokenExpiresAtUtc,
            login.OrganizationId);
        if (rememberMe)
            SessionStorage.Save(_session);
        else
            SessionStorage.Clear();
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(
                HttpMethod.Post, "auth/logout", cancellationToken);
            await SendAuthorizedAsync<object>(request, cancellationToken);
        }
        finally
        {
            ClearSession();
        }
    }

    public void ClearSession()
    {
        _session = null;
        SessionStorage.Clear();
    }

    public async Task<IReadOnlyList<ProjectResponse>> ListMyProjectsAsync(
        CancellationToken cancellationToken = default)
    {
        var projects = new List<ProjectResponse>();
        var page = 1;
        int totalCount;
        do
        {
            using var request = await CreateAuthorizedRequestAsync(
                HttpMethod.Get,
                $"projects?source=OpenSource&onlyOwnedByCurrentUser=true&page={page}&pageSize=100",
                cancellationToken);
            var result = await SendAuthorizedAsync<ProjectPageResponse>(request, cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách project.");
            projects.AddRange(result.Items);
            totalCount = result.TotalCount;
            page++;
        } while (projects.Count < totalCount);

        return projects;
    }

    public async Task<OrganizationResponse> GetCompanyAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var result = await SendAuthorizedAsync<OrganizationResponse>(
            HttpMethod.Get,
            $"organizations/companies/{companyId}",
            null,
            cancellationToken);
        return result ?? throw new TaskMindApiException("API không trả về thông tin công ty.");
    }

    public async Task UpdateCompanyAsync(
        Guid companyId,
        OrganizationUpdateRequest update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        await SendAuthorizedAsync<object>(
            HttpMethod.Patch,
            $"organizations/companies/{companyId}",
            update,
            cancellationToken);
    }

    public async Task<OrganizationResponse> GetSchoolAsync(
        Guid schoolId,
        CancellationToken cancellationToken = default)
    {
        var result = await SendAuthorizedAsync<OrganizationResponse>(
            HttpMethod.Get,
            $"organizations/schools/{schoolId}",
            null,
            cancellationToken);
        return result ?? throw new TaskMindApiException("API không trả về thông tin nhà trường.");
    }

    public async Task UpdateSchoolAsync(
        Guid schoolId,
        OrganizationUpdateRequest update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        await SendAuthorizedAsync<object>(
            HttpMethod.Patch,
            $"organizations/schools/{schoolId}",
            update,
            cancellationToken);
    }

    public async Task<Guid> CreateProjectAsync(
        string title,
        string description,
        CancellationToken cancellationToken = default)
    {
        var result = await SendAuthorizedAsync<Guid>(
            HttpMethod.Post,
            "projects",
            new CreateProjectRequest(title, description, "OpenSource", null),
            cancellationToken);
        return result;
    }

    public async Task UpdateProjectAsync(
        Guid projectId,
        string title,
        string description,
        string currentStatus,
        string nextStatus,
        CancellationToken cancellationToken = default)
    {
        await SendAuthorizedAsync<object>(
            HttpMethod.Patch,
            $"projects/{projectId}",
            new UpdateProjectRequest(title, description),
            cancellationToken);

        if (string.Equals(currentStatus, nextStatus, StringComparison.OrdinalIgnoreCase))
            return;

        var route = nextStatus switch
        {
            "InProgress" => "resume",
            "Paused" => "pause",
            "Completed" => "complete",
            "Cancelled" => "cancel",
            _ => throw new ArgumentOutOfRangeException(nameof(nextStatus), nextStatus, "Trạng thái project không hợp lệ.")
        };
        await SendAuthorizedAsync<object>(
            HttpMethod.Post,
            $"projects/{projectId}/{route}",
            new ProjectReasonRequest("Cập nhật trạng thái từ TaskMind.Apps."),
            cancellationToken);
    }

    public async Task EnsureProjectRepositoryAsync(
        Guid projectId,
        string storageProvider,
        string storageRootRef,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = await CreateAuthorizedRequestAsync(
                HttpMethod.Get, $"projects/{projectId}/repository", cancellationToken);
            var repository = await SendAuthorizedAsync<ProjectRepositoryResponse>(request, cancellationToken)
                ?? throw new TaskMindApiException("API không trả về thông tin kho tài nguyên.");
            if (!string.Equals(repository.StorageProvider, storageProvider, StringComparison.OrdinalIgnoreCase))
                throw new TaskMindApiException(
                    $"Project đã cấu hình kho {repository.StorageProvider}; không thể dùng {storageProvider}.");
        }
        catch (TaskMindApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            await SendAuthorizedAsync<Guid>(
                HttpMethod.Post,
                $"projects/{projectId}/repository",
                new CreateRepositoryRequest(storageProvider, storageRootRef),
                cancellationToken);
        }
    }

    public async Task SaveStorageFileVersionAsync(
        Guid projectId,
        string environment,
        string path,
        string storageObjectRef,
        string version,
        string description,
        CancellationToken cancellationToken = default)
    {
        var savedVersion = await SendAuthorizedAsync<StorageFileVersionResponse>(
            HttpMethod.Post,
            $"projects/{projectId}/repository/environments/{Uri.EscapeDataString(environment)}/files/versions",
            new SaveStorageFileVersionRequest(path, storageObjectRef, version, description),
            cancellationToken);
        if (savedVersion is null)
            throw new TaskMindApiException("API không xác nhận việc lưu metadata phiên bản file.");
    }

    public async Task<IReadOnlyList<StorageFileVersionResponse>> ListStorageFileVersionsAsync(
        Guid projectId,
        string environment,
        CancellationToken cancellationToken = default)
    {
        var versions = new List<StorageFileVersionResponse>();
        var page = 1;
        int totalCount;
        do
        {
            using var request = await CreateAuthorizedRequestAsync(
                HttpMethod.Get,
                $"projects/{projectId}/repository/environments/{Uri.EscapeDataString(environment)}/files/versions?page={page}&pageSize=100",
                cancellationToken);
            var result = await SendAuthorizedAsync<StorageFileVersionPageResponse>(request, cancellationToken)
                ?? throw new TaskMindApiException("API không trả về lịch sử phiên bản file.");
            versions.AddRange(result.Items);
            totalCount = result.TotalCount;
            page++;
        } while (versions.Count < totalCount);

        return versions;
    }

    public Task<T?> SendAuthenticatedAsync<T>(
        HttpMethod method,
        string path,
        object? requestBody = null,
        CancellationToken cancellationToken = default) =>
        SendAuthorizedAsync<T>(method, path, requestBody, cancellationToken);

    private async Task<T?> SendAuthorizedAsync<T>(
        HttpMethod method,
        string path,
        object? content,
        CancellationToken cancellationToken)
    {
        using var request = await CreateAuthorizedRequestAsync(method, path, cancellationToken);
        if (content is not null)
            request.Content = JsonContent.Create(content, options: JsonOptions);
        return await SendAuthorizedAsync<T>(request, cancellationToken);
    }

    private async Task<T?> SendAuthorizedAsync<T>(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using var response = await Http.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<T>(response, cancellationToken);
    }

    private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(
        HttpMethod method,
        string path,
        CancellationToken cancellationToken)
    {
        await EnsureValidSessionAsync(cancellationToken);
        var session = _session ?? throw new TaskMindApiException(
            "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
            HttpStatusCode.Unauthorized);
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return request;
    }

    private async Task EnsureValidSessionAsync(CancellationToken cancellationToken)
    {
        if (_session is null)
            throw new TaskMindApiException(
                "Cần đăng nhập để sử dụng API.",
                HttpStatusCode.Unauthorized);
        if (_session.AccessTokenExpiresAtUtc > DateTimeOffset.UtcNow.AddSeconds(30))
            return;

        await RefreshLock.WaitAsync(cancellationToken);
        try
        {
            if (_session is null)
                throw new TaskMindApiException("Phiên đăng nhập đã hết hạn.", HttpStatusCode.Unauthorized);
            if (_session.AccessTokenExpiresAtUtc > DateTimeOffset.UtcNow.AddSeconds(30))
                return;
            if (_session.RefreshTokenExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                ClearSession();
                throw new TaskMindApiException("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.", HttpStatusCode.Unauthorized);
            }

            var refreshed = await SendAsync<LoginResultResponse>(
                HttpMethod.Post,
                "auth/refresh-tokens",
                new RefreshTokenRequest(_session.RefreshToken),
                cancellationToken);
            if (refreshed is null)
                throw new TaskMindApiException("API làm mới phiên không trả về dữ liệu.");

            var organizationId = _session.OrganizationId;
            _session = new StoredApiSession(
                refreshed.AccountId,
                refreshed.Email,
                refreshed.Role,
                refreshed.AccessToken,
                refreshed.AccessTokenExpiresAtUtc,
                refreshed.RefreshToken,
                refreshed.RefreshTokenExpiresAtUtc,
                refreshed.OrganizationId ?? organizationId);
            if (SessionStorage.Load() is not null)
                SessionStorage.Save(_session);
        }
        catch (TaskMindApiException exception) when (
            exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            ClearSession();
            throw;
        }
        finally
        {
            RefreshLock.Release();
        }
    }

    private async Task<T?> SendAsync<T>(
        HttpMethod method,
        string path,
        object content,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(content, options: JsonOptions)
        };
        using var response = await Http.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<T>(response, cancellationToken);
    }

    private static async Task<T?> ReadResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        ApiEnvelope<T>? envelope = null;
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                envelope = JsonSerializer.Deserialize<ApiEnvelope<T>>(body, JsonOptions);
            }
            catch (JsonException)
            {
                if (!response.IsSuccessStatusCode)
                    throw new TaskMindApiException(
                        ExtractProblemMessage(body),
                        response.StatusCode);
                throw new TaskMindApiException("API trả về JSON không đúng định dạng.");
            }
        }

        if (!response.IsSuccessStatusCode || envelope?.StatusCode is >= 400)
            throw new TaskMindApiException(
                string.IsNullOrWhiteSpace(envelope?.Message)
                    ? ExtractProblemMessage(body)
                    : envelope.Message,
                response.StatusCode);
        if (envelope is null)
        {
            if (response.StatusCode == HttpStatusCode.NoContent)
                return default;
            throw new TaskMindApiException("API trả về phản hồi rỗng.");
        }

        return envelope.Data;
    }

    private static string ExtractProblemMessage(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.TryGetProperty("detail", out var detail) &&
                detail.ValueKind == JsonValueKind.String)
                return detail.GetString() ?? "Yêu cầu API thất bại.";
            if (document.RootElement.TryGetProperty("title", out var title) &&
                title.ValueKind == JsonValueKind.String)
                return title.GetString() ?? "Yêu cầu API thất bại.";
        }
        catch (JsonException)
        {
        }

        return string.IsNullOrWhiteSpace(body) ? "Yêu cầu API thất bại." : body;
    }

    private sealed record ApiEnvelope<T>(int StatusCode, string Status, string Message, T? Data);
    private sealed record LoginRequest(string Email, string Password);
    private sealed record SelectRoleRequest(string SelectionToken, string Role);
    private sealed record RefreshTokenRequest(string RefreshToken);
    private sealed record CreateProjectRequest(string Title, string Description, string SourceType, Guid? OwningEntityId);
    private sealed record UpdateProjectRequest(string Title, string Description);
    private sealed record ProjectReasonRequest(string Reason);
    private sealed record CreateRepositoryRequest(string StorageProvider, string StorageRootRef);
    private sealed record SaveStorageFileVersionRequest(
        string Path, string StorageObjectRef, string Version, string Description);
    private sealed record ProjectPageResponse(
        IReadOnlyCollection<ProjectResponse> Items, int Page, int PageSize, int TotalCount);
    private sealed record ProjectRepositoryResponse(
        Guid Id, Guid ProjectId, string StorageProvider, string StorageRootRef, long TotalSize);
    private sealed record StorageFileVersionPageResponse(
        IReadOnlyCollection<StorageFileVersionResponse> Items, int Page, int PageSize, int TotalCount);

    public sealed record LoginStepResponse(
        Guid UserId,
        bool RequiresRoleSelection,
        IReadOnlyCollection<string> AvailableRoles,
        string? SelectionToken,
        LoginResultResponse? Authentication);

    public sealed record LoginResultResponse(
        Guid AccountId,
        string Email,
        string FullName,
        string Role,
        string AccessToken,
        DateTimeOffset AccessTokenExpiresAtUtc,
        string RefreshToken,
        DateTimeOffset RefreshTokenExpiresAtUtc,
        Guid? OrganizationId = null);

    public sealed record OrganizationAddressResponse(string Street, string City, string Country);

    public sealed record OrganizationUpdateRequest(
        string Name,
        string Field,
        string Email,
        string Phone,
        OrganizationAddressResponse Address);

    public sealed record OrganizationResponse(
        Guid Id,
        string Name,
        string Field,
        string Email,
        string Phone,
        OrganizationAddressResponse Address,
        string MembershipPackage);

    public sealed record ProjectResponse(
        Guid Id, string Title, string Description, string SourceType, Guid? OwningEntityId,
        bool IsExchangeProject, string Status, int ActiveMemberCount, DateTime CreatedAtUtc);

    public sealed record StorageFileVersionResponse(
        string FileName,
        string TargetPath,
        string Version,
        string? UploadedBy,
        string Description,
        DateTime UploadedAt,
        string? Content,
        bool IsHidden,
        string? GoogleDriveFileId,
        string? StorageObjectId);

    private sealed record StoredApiSession(
        Guid AccountId,
        string Email,
        string Role,
        string AccessToken,
        DateTimeOffset AccessTokenExpiresAtUtc,
        string RefreshToken,
        DateTimeOffset RefreshTokenExpiresAtUtc,
        Guid? OrganizationId = null);
}

public sealed class TaskMindApiException : Exception
{
    public TaskMindApiException(string message, HttpStatusCode? statusCode = null)
        : base(message) => StatusCode = statusCode;

    public HttpStatusCode? StatusCode { get; }
}
