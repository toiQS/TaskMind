using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TaskMind.Apps.Services
{
    public sealed class AuthServices
    {
        private readonly ApiServices _client = new();

        public async Task<LoginStepResponse> LoginAsync(
            string email,
            string password,
            bool rememberMe,
            CancellationToken cancellationToken = default)
        {
            var response = await ApiServices.Http.PostAsJsonAsync(
                "auth/login",
                new { email, password, rememberMe },
                cancellationToken);

            var envelope = await ReadResponseAsync<LoginStepResponse>(response, cancellationToken);
            if (!envelope.Succeeded || envelope.Data is null)
                throw new ApiException(envelope.Message);

            return envelope.Data;
        }

        public async Task<AccountResponse> RegisterAsync(
            string email,
            string password,
            string citizenId,
            string displayName,
            string accountType = "User",
            CancellationToken cancellationToken = default)
        {
            var response = await ApiServices.Http.PostAsJsonAsync(
                "auth/registrations",
                new { email, password, citizenId, displayName, accountType },
                cancellationToken);
            var envelope = await ReadResponseAsync<AccountResponse>(response, cancellationToken);
            if (!envelope.Succeeded || envelope.Data is null)
                throw new ApiException(envelope.Message);
            return envelope.Data;
        }

        public async Task<OperationResponse> RequestEmailVerificationAsync(string email, CancellationToken cancellationToken = default) =>
            await PostOperationAsync("auth/email-verification-requests", new { email }, cancellationToken);

        public async Task<OperationResponse> ConfirmEmailVerificationAsync(string email, string token, CancellationToken cancellationToken = default) =>
            await PostOperationAsync("auth/email-verifications/confirm", new { email, token }, cancellationToken);

        public async Task<OperationResponse> RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default) =>
            await PostOperationAsync("auth/password-reset-requests", new { email }, cancellationToken);

        public async Task<OperationResponse> ConfirmPasswordResetAsync(string email, string token, string newPassword, CancellationToken cancellationToken = default) =>
            await PostOperationAsync("auth/password-reset-requests/confirm", new { email, token, newPassword }, cancellationToken);

        public async Task<OperationResponse> LogoutAsync(CancellationToken cancellationToken = default)
        {
            var response = await ApiServices.Http.PostAsync("auth/logout", null, cancellationToken);
            var envelope = await ReadResponseAsync<OperationResponse>(response, cancellationToken);
            SetBearerToken(null);
            if (!envelope.Succeeded || envelope.Data is null)
                throw new ApiException(envelope.Message);
            return envelope.Data;
        }

        private async Task<OperationResponse> PostOperationAsync(string route, object body, CancellationToken cancellationToken)
        {
            var response = await ApiServices.Http.PostAsJsonAsync(route, body, cancellationToken);
            var envelope = await ReadResponseAsync<OperationResponse>(response, cancellationToken);
            if (!envelope.Succeeded || envelope.Data is null)
                throw new ApiException(envelope.Message);
            return envelope.Data;
        }

        public async Task<LoginResultResponse> SelectRoleAsync(
            string role,
            string selectionToken,
            CancellationToken cancellationToken = default)
        {
            var response = await ApiServices.Http.PostAsJsonAsync(
                "auth/login/roles",
                new { role, selectionToken },
                cancellationToken);

            var envelope = await ReadResponseAsync<LoginStepResponse>(response, cancellationToken);
            if (!envelope.Succeeded || envelope.Data?.Authentication is null)
                throw new ApiException(envelope.Message);

            SetBearerToken(envelope.Data.Authentication.AccessToken);
            ApiServices.SetOrganizationId(envelope.Data.Authentication.OrganizationId);
            return envelope.Data.Authentication;
        }

        public async Task<ApiEnvelope<T>> ReadResponseAsync<T>(
            HttpResponseMessage response,
            CancellationToken cancellationToken)
        {
            ApiEnvelope<T>? envelope;
            try
            {
                envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<T>>(cancellationToken: cancellationToken);
            }
            catch (HttpRequestException)
            {
                throw new ApiException("Không thể đọc phản hồi từ máy chủ.");
            }

            return envelope ?? new ApiEnvelope<T>(false, "error", "Máy chủ trả về phản hồi không hợp lệ.", default);
        }

        public void SetBearerToken(string accessToken)
        {
            ApiServices.Http.DefaultRequestHeaders.Authorization =
                string.IsNullOrWhiteSpace(accessToken)
                    ? null
                    : new AuthenticationHeaderValue("Bearer", accessToken);
        }

        #region model
        public sealed record LoginStepResponse(
            Guid AccountId,
            string DisplayName,
            string AccessToken,
            string RefreshToken,
            DateTimeOffset ExpiresAt,
            IReadOnlyList<string> Roles,
            bool RequiresRoleSelection,
            string? SelectionToken,
            Guid? OrganizationId = null,
            string? DepartmentRole = null,
            bool CanManageRecruitment = false,
            string Email = "",
            DateTimeOffset RefreshTokenExpiresAtUtc = default)
        {
            public Guid UserId => AccountId;
            public IReadOnlyCollection<string> AvailableRoles => Roles;
            public LoginResultResponse? Authentication
            {
                get
                {
                    if (RequiresRoleSelection)
                        return null;
                    if (Roles.Count != 1)
                        throw new ApiException("Máy chủ trả về số vai trò đăng nhập không hợp lệ.");

                    return new LoginResultResponse(
                        AccountId,
                        Email,
                        DisplayName,
                        Roles[0],
                        AccessToken,
                        ExpiresAt,
                        RefreshToken,
                        RefreshTokenExpiresAtUtc,
                        OrganizationId,
                        DepartmentRole,
                        CanManageRecruitment);
                }
            }
        }

        public sealed record AccountResponse(Guid AccountId, string Email, string FullName, IReadOnlyList<string> Roles);

        public sealed record OperationResponse(Guid? Id, string Status, string Message);

        public sealed record LoginResultResponse(
       Guid AccountId,
       string Email,
       string FullName,
       string Role,
       string AccessToken,
       DateTimeOffset AccessTokenExpiresAtUtc,
       string RefreshToken,
       DateTimeOffset RefreshTokenExpiresAtUtc,
       Guid? OrganizationId = null,
       string? DepartmentRole = null,
       bool CanManageRecruitment = false);

        public sealed record ApiEnvelope<T>(bool Succeeded, string Code, string Message, T? Data);

        public sealed class ApiException : Exception
        {
            public ApiException(string message) : base(message) { }
        }

        #endregion
    }
}
