using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using static System.Net.WebRequestMethods;

namespace TaskMind.Apps.Services
{
    public class ApiServices
    {
        private const string DefaultBaseAddress = "https://localhost:7254/api/";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

        private static readonly SemaphoreSlim RefreshLock = new(1, 1);
        public static readonly HttpClient Http = new()
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        public static ApiServices Shared { get; } = new();
        public static Guid? OrganizationId { get; private set; }

        public async Task<ApiEnvelope<T>> GetAsync<T>(string route, CancellationToken cancellationToken = default)
        {
            var response = await Http.GetAsync(route, cancellationToken);
            return await ReadAsync<T>(response, cancellationToken);
        }

        public async Task<ApiEnvelope<T>> PostAsync<T>(string route, object? body = null, CancellationToken cancellationToken = default)
        {
            var response = body is null
                ? await Http.PostAsync(route, null, cancellationToken)
                : await Http.PostAsJsonAsync(route, body, JsonOptions, cancellationToken);
            return await ReadAsync<T>(response, cancellationToken);
        }

        public async Task<ApiEnvelope<T>> PatchAsync<T>(string route, object body, CancellationToken cancellationToken = default)
        {
            var response = await Http.PatchAsJsonAsync(route, body, JsonOptions, cancellationToken);
            return await ReadAsync<T>(response, cancellationToken);
        }

        public async Task<ApiEnvelope<T>> DeleteAsync<T>(string route, CancellationToken cancellationToken = default)
        {
            var response = await Http.DeleteAsync(route, cancellationToken);
            return await ReadAsync<T>(response, cancellationToken);
        }

        public static void SetBearerToken(string? accessToken)
        {
            Http.DefaultRequestHeaders.Authorization =
                string.IsNullOrWhiteSpace(accessToken)
                    ? null
                    : new AuthenticationHeaderValue("Bearer", accessToken);
            if (string.IsNullOrWhiteSpace(accessToken))
                OrganizationId = null;
        }

        public static void SetOrganizationId(Guid? organizationId) => OrganizationId = organizationId;

        private static async Task<ApiEnvelope<T>> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            try
            {
                var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<T>>(JsonOptions, cancellationToken);
                if (envelope is not null)
                    return envelope;
            }
            catch (NotSupportedException) { }
            catch (JsonException) { }

            var message = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(message))
                return new ApiEnvelope<T>(false, "error", message.Trim(), default);

            return new ApiEnvelope<T>(false, "error", $"Máy chủ API trả về HTTP {(int)response.StatusCode}.", default);
        }

        public sealed record ApiEnvelope<T>(bool Succeeded, string Code, string Message, T? Data);

        public sealed class ApiException : Exception
        {
            public ApiException(string message) : base(message) { }
        }

        public ApiServices()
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
            
    }
}
