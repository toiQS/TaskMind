using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Companies;

internal static class CompanyApiContext
{
    internal static Guid? CompanyId => ApiServices.OrganizationId ?? ReadCompanyId();
    internal static Guid? UserId => ReadGuidClaim(
        "sub", "nameid", "userId", "user_id", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");

    internal static async Task<T> GetRequiredAsync<T>(string route, CancellationToken cancellationToken = default)
    {
        var response = await ApiServices.Shared.GetAsync<T>(route, cancellationToken);
        return RequireData(response);
    }

    internal static async Task<T> PostRequiredAsync<T>(
        string route, object? body = null, CancellationToken cancellationToken = default)
    {
        var response = await ApiServices.Shared.PostAsync<T>(route, body, cancellationToken);
        return RequireData(response);
    }

    internal static async Task<T> PatchRequiredAsync<T>(
        string route, object body, CancellationToken cancellationToken = default)
    {
        var response = await ApiServices.Shared.PatchAsync<T>(route, body, cancellationToken);
        return RequireData(response);
    }

    internal static string RequireCompanyId()
    {
        var id = CompanyId;
        if (id is null || id == Guid.Empty)
            throw new ApiServices.ApiException("Không tìm thấy mã công ty trong phiên đăng nhập hiện tại.");
        return id.Value.ToString();
    }

    internal static T RequireData<T>(ApiServices.ApiEnvelope<T> response)
    {
        if (!response.Succeeded || response.Data is null)
            throw new ApiServices.ApiException(response.Message);
        return response.Data;
    }

    private static Guid? ReadCompanyId()
        => ReadGuidClaim("organizationId", "organization_id", "companyId", "company_id", "org_id");

    private static Guid? ReadGuidClaim(params string[] claimNames)
    {
        var token = ApiServices.Http.DefaultRequestHeaders.Authorization?.Parameter;
        if (string.IsNullOrWhiteSpace(token))
            return null;

        try
        {
            var payload = token.Split('.')[1];
            payload = payload.Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            using var document = JsonDocument.Parse(json);
            foreach (var claim in document.RootElement.EnumerateObject())
            {
                if (!claimNames.Contains(claim.Name, StringComparer.OrdinalIgnoreCase))
                    continue;

                if (claim.Value.ValueKind == JsonValueKind.String &&
                    Guid.TryParse(claim.Value.GetString(), out var companyId))
                    return companyId;
            }
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or JsonException or IndexOutOfRangeException)
        {
        }

        return null;
    }

    internal sealed record Page<T>(
        IReadOnlyList<T> Items,
        [property: JsonPropertyName("page")] int PageNumber,
        int PageSize,
        int TotalCount);
}
