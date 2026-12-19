using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using Microsoft.AspNetCore.RateLimiting;
using MediatR;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Authentication and current-account endpoints used before and after role selection.
/// <para>VI: Các API xác thực và tài khoản hiện tại, dùng trước và sau khi chọn vai trò.</para>
/// </summary>
public sealed class AuthController : ApiScaffoldControllerBase
{
    public AuthController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Creates a personal account and starts the email-verification flow.
    /// <para>VI: Tạo tài khoản cá nhân và bắt đầu quy trình xác minh email.</para>
    /// </summary>
    [HttpPost("auth/registrations")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Register an account / Đăng ký tài khoản")]
    public Task<ActionResult<ApiResult<AccountResult>>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new RegisterCommand(request.Email, request.Password, request.CitizenId,
                request.DisplayName, request.AccountType),
            result => new AccountResult(
                result.AccountId, result.Email, request.DisplayName, ["User"]),
            cancellationToken);

    /// <summary>
    ///     Validates credentials and returns a session with available roles.
    /// <para>VI: Xác thực thông tin đăng nhập và trả về phiên cùng các vai trò khả dụng.</para>
    /// </summary>
    [HttpPost("auth/login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Log in / Đăng nhập")]
    public Task<ActionResult<ApiResult<AuthenticationResult>>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new LoginCommand(request.Email, request.Password),
            ToAuthenticationResult,
            cancellationToken);

    /// <summary>
    ///     Selects the active workspace role for the authenticated account.
    /// <para>VI: Chọn vai trò không gian làm việc đang hoạt động cho tài khoản đã xác thực.</para>
    /// </summary>
    [HttpPost("auth/login/roles")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Select a login role / Chọn vai trò đăng nhập")]
    public Task<ActionResult<ApiResult<AuthenticationResult>>> SelectRole(
        [FromBody] SelectRoleRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new SelectLoginRoleCommand(request.SelectionToken, request.Role),
            ToAuthenticationResult,
            cancellationToken);

    /// <summary>
    ///     Issues a new access token using a valid refresh token.
    /// <para>VI: Cấp access token mới bằng refresh token còn hiệu lực.</para>
    /// </summary>
    [HttpPost("auth/refresh-tokens")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Refresh session tokens / Làm mới token phiên")]
    public Task<ActionResult<ApiResult<AuthenticationResult>>> RefreshTokens(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new RefreshTokensCommand(request.RefreshToken),
            ToAuthenticationResult,
            cancellationToken);

    /// <summary>
    ///     Ends the current session and invalidates its refresh token.
    /// <para>VI: Kết thúc phiên hiện tại và vô hiệu hóa refresh token.</para>
    /// </summary>
    [HttpPost("auth/logout")]
    [EndpointSummary("Log out / Đăng xuất")]
    public Task<ActionResult<ApiResult<OperationResult>>> Logout(CancellationToken cancellationToken) =>
        TryGetAccountId(out var accountId)
            ? Execute(
                new LogoutCommand(accountId),
                (succeeded, message) => new OperationResult(null, succeeded ? "success" : "failed", message),
                cancellationToken)
            : Task.FromResult<ActionResult<ApiResult<OperationResult>>>(
                Unauthorized(new ApiResult<OperationResult>(false, "unauthorized",
                    "Không xác định được tài khoản hiện tại.", null)));

    /// <summary>
    ///     Sends an email containing a verification link for the account.
    /// <para>VI: Gửi email chứa liên kết xác minh tài khoản.</para>
    /// </summary>
    [HttpPost("auth/email-verification-requests")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Request email verification / Yêu cầu xác minh email")]
    public Task<ActionResult<ApiResult<OperationResult>>> RequestEmailVerification(
        [FromBody] EmailRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new RequestEmailVerificationCommand(request.Email),
            (succeeded, message) => new OperationResult(null, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Confirms the email address using the token delivered by email.
    /// <para>VI: Xác nhận địa chỉ email bằng token đã nhận qua email.</para>
    /// </summary>
    [HttpPost("auth/email-verifications/confirm")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Confirm email verification / Xác nhận email")]
    public Task<ActionResult<ApiResult<OperationResult>>> ConfirmEmailVerification(
        [FromBody] AccountVerificationRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new ConfirmEmailVerificationCommand(request.Email, request.Token),
            (succeeded, message) => new OperationResult(null, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Sends a time-limited password-reset link to the supplied email.
    /// <para>VI: Gửi liên kết đặt lại mật khẩu có thời hạn đến email được cung cấp.</para>
    /// </summary>
    [HttpPost("auth/password-reset-requests")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Request password reset / Yêu cầu đặt lại mật khẩu")]
    public Task<ActionResult<ApiResult<OperationResult>>> RequestPasswordReset(
        [FromBody] EmailRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new RequestPasswordResetCommand(request.Email),
            (succeeded, message) => new OperationResult(null, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Sets a new password after validating the reset token.
    /// <para>VI: Đặt mật khẩu mới sau khi xác thực token đặt lại.</para>
    /// </summary>
    [HttpPost("auth/password-reset-requests/confirm")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [EndpointSummary("Confirm password reset / Xác nhận đặt lại mật khẩu")]
    public Task<ActionResult<ApiResult<OperationResult>>> ConfirmPasswordReset(
        [FromBody] AccountVerificationRequest request,
        CancellationToken cancellationToken) =>
        Execute(
            new ConfirmPasswordResetCommand(request.Email, request.Token, request.NewPassword ?? string.Empty),
            (succeeded, message) => new OperationResult(null, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Returns the identity and roles associated with the current access token.
    /// <para>VI: Trả về danh tính và vai trò gắn với access token hiện tại.</para>
    /// </summary>
    [HttpGet("me")]
    [EndpointSummary("Get current account / Lấy tài khoản hiện tại")]
    public Task<ActionResult<ApiResult<AccountResult>>> GetCurrentAccount(CancellationToken cancellationToken) =>
        TryGetAccountId(out var accountId)
            ? Execute(
                new GetCurrentAccountQuery(accountId),
                account => new AccountResult(
                    account.AccountId, account.Email, account.FullName, [account.Role]),
                cancellationToken)
            : Task.FromResult<ActionResult<ApiResult<AccountResult>>>(
                Unauthorized(new ApiResult<AccountResult>(false, "unauthorized",
                    "Không xác định được tài khoản hiện tại.", null)));

    private bool TryGetAccountId(out Guid accountId)
    {
        var claim = User.FindFirst("sub")?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out accountId);
    }

    private static AuthenticationResult ToAuthenticationResult(LoginStepDto step)
    {
        var authentication = step.Authentication;
        return new AuthenticationResult(
            authentication?.AccountId ?? step.UserId,
            authentication?.FullName ?? string.Empty,
            authentication?.AccessToken ?? string.Empty,
            authentication?.RefreshToken ?? string.Empty,
            authentication?.AccessTokenExpiresAtUtc ?? DateTimeOffset.MinValue,
            authentication is null ? step.AvailableRoles.ToArray() : [authentication.Role],
            step.RequiresRoleSelection,
            step.SelectionToken,
            authentication?.OrganizationId,
            authentication?.DepartmentRole,
            authentication?.CanManageRecruitment ?? false,
            authentication?.Email ?? string.Empty,
            authentication?.RefreshTokenExpiresAtUtc ?? DateTimeOffset.MinValue);
    }

    private static AuthenticationResult ToAuthenticationResult(LoginResultDto result) =>
        new(result.AccountId, result.FullName, result.AccessToken, result.RefreshToken,
            result.AccessTokenExpiresAtUtc, [result.Role],
            OrganizationId: result.OrganizationId,
            DepartmentRole: result.DepartmentRole,
            CanManageRecruitment: result.CanManageRecruitment,
            Email: result.Email,
            RefreshTokenExpiresAtUtc: result.RefreshTokenExpiresAtUtc);
}
