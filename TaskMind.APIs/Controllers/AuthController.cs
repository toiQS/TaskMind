using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using TaskMind.ApplicationLayers.Features.Auths;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.APIs.Controllers;

/// <summary>Các API xác thực và tài khoản hiện tại.</summary>
public sealed class AuthController : ApiScaffoldControllerBase
{
    public AuthController(IMediator mediator) : base(mediator) { }

    [HttpPost("auth/registrations")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Register an account / Đăng ký tài khoản")]
    public async Task<ActionResult<ApiResult<AccountResult>>> Register(
        [FromBody] RegisterRequest request, CancellationToken ct) =>
        await Execute(new RegisterCommand(request.Email, request.Password, request.CitizenId,
                request.DisplayName, request.AccountType),
            r => new AccountResult(r.AccountId, r.Email, request.DisplayName, ["User"]), ct);

    [HttpPost("auth/login")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Log in / Đăng nhập")]
    public async Task<ActionResult<ApiResult<AuthenticationResult>>> Login(
        [FromBody] LoginRequest request, CancellationToken ct) =>
        await Execute(new LoginCommand(request.Email, request.Password), ToAuthenticationResult, ct);

    [HttpPost("auth/login/roles")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Select a login role / Chọn vai trò đăng nhập")]
    public async Task<ActionResult<ApiResult<AuthenticationResult>>> SelectRole(
        [FromBody] SelectRoleRequest request, CancellationToken ct) =>
        await Execute(new SelectLoginRoleCommand(request.SelectionToken, request.Role), ToAuthenticationResult, ct);

    [HttpPost("auth/refresh-tokens")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Refresh session tokens / Làm mới token phiên")]
    public async Task<ActionResult<ApiResult<AuthenticationResult>>> RefreshTokens(
        [FromBody] RefreshTokenRequest request, CancellationToken ct) =>
        await Execute(new RefreshTokensCommand(request.RefreshToken), ToAuthenticationResult, ct);

    [HttpPost("auth/logout")]
    [EndpointSummary("Log out / Đăng xuất")]
    public async Task<ActionResult<ApiResult<OperationResult>>> Logout(CancellationToken ct) =>
        TryGetAccountId(out var accountId)
            ? await Execute(new LogoutCommand(accountId), ToOperationResult, ct)
            : await UnknownAccount<OperationResult>();

    [HttpPost("auth/email-verification-requests")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Request email verification / Yêu cầu xác minh email")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RequestEmailVerification(
        [FromBody] EmailRequest request, CancellationToken ct) =>
        await Execute(new RequestEmailVerificationCommand(request.Email), ToOperationResult, ct);

    [HttpPost("auth/email-verifications/confirm")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Confirm email verification / Xác nhận email")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ConfirmEmailVerification(
        [FromBody] AccountVerificationRequest request, CancellationToken ct) =>
        await Execute(new ConfirmEmailVerificationCommand(request.Email, request.Token), ToOperationResult, ct);

    [HttpPost("auth/password-reset-requests")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Request password reset / Yêu cầu đặt lại mật khẩu")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RequestPasswordReset(
        [FromBody] EmailRequest request, CancellationToken ct) =>
        await Execute(new RequestPasswordResetCommand(request.Email), ToOperationResult, ct);

    [HttpPost("auth/password-reset-requests/confirm")]
    [AllowAnonymous, EnableRateLimiting("auth")]
    [EndpointSummary("Confirm password reset / Xác nhận đặt lại mật khẩu")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ConfirmPasswordReset(
        [FromBody] AccountVerificationRequest request, CancellationToken ct) =>
        await Execute(new ConfirmPasswordResetCommand(request.Email, request.Token,
            request.NewPassword ?? string.Empty), ToOperationResult, ct);

    [HttpGet("me")]
    [EndpointSummary("Get current account / Lấy tài khoản hiện tại")]
    public async Task<ActionResult<ApiResult<AccountResult>>> GetCurrentAccount(CancellationToken ct) =>
        TryGetAccountId(out var accountId)
            ? await Execute(new GetCurrentAccountQuery(accountId),
                a => new AccountResult(a.AccountId, a.Email, a.FullName, [a.Role]), ct)
            : await UnknownAccount<AccountResult>();

    private bool TryGetAccountId(out Guid accountId) => Guid.TryParse(
        User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out accountId);

    private Task<ActionResult<ApiResult<T>>> UnknownAccount<T>() =>
        Task.FromResult<ActionResult<ApiResult<T>>>(Unauthorized(new ApiResult<T>(
            false, "unauthorized", "Không xác định được tài khoản hiện tại.", default)));

    private static OperationResult ToOperationResult(bool succeeded, string message) =>
        new(null, succeeded ? "success" : "failed", message);

    private static AuthenticationResult ToAuthenticationResult(LoginStepDto step) =>
        step.Authentication is { } done
            ? ToAuthenticationResult(done)
            : new AuthenticationResult(step.UserId, string.Empty, string.Empty, string.Empty,
                DateTimeOffset.MinValue, step.AvailableRoles.ToArray(),
                step.RequiresRoleSelection, step.SelectionToken);

    private static AuthenticationResult ToAuthenticationResult(LoginResultDto r) =>
        new(r.AccountId, r.FullName, r.AccessToken, r.RefreshToken, r.AccessTokenExpiresAtUtc, [r.Role],
            OrganizationId: r.OrganizationId,
            DepartmentRole: r.DepartmentRole,
            CanManageRecruitment: r.CanManageRecruitment,
            Email: r.Email,
            RefreshTokenExpiresAtUtc: r.RefreshTokenExpiresAtUtc);
}
