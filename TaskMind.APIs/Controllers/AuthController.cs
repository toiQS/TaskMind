using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Authentication and current-account endpoints used before and after role selection.
/// <para>VI: Các API xác thực và tài khoản hiện tại, dùng trước và sau khi chọn vai trò.</para>
/// </summary>
public sealed class AuthController : ApiScaffoldControllerBase
{
    /// <summary>
    ///     Creates a personal account and starts the email-verification flow.
    /// <para>VI: Tạo tài khoản cá nhân và bắt đầu quy trình xác minh email.</para>
    /// </summary>
    [HttpPost("auth/registrations")]
    [AllowAnonymous]
    [EndpointSummary("Register an account / Đăng ký tài khoản")]
    public ActionResult<ApiResult<AccountResult>> Register([FromBody] RegisterRequest request) =>
        NotImplemented<AccountResult>(nameof(Register));

    /// <summary>
    ///     Validates credentials and returns a session with available roles.
    /// <para>VI: Xác thực thông tin đăng nhập và trả về phiên cùng các vai trò khả dụng.</para>
    /// </summary>
    [HttpPost("auth/login")]
    [AllowAnonymous]
    [EndpointSummary("Log in / Đăng nhập")]
    public ActionResult<ApiResult<AuthenticationResult>> Login([FromBody] LoginRequest request) =>
        NotImplemented<AuthenticationResult>(nameof(Login));

    /// <summary>
    ///     Selects the active workspace role for the authenticated account.
    /// <para>VI: Chọn vai trò không gian làm việc đang hoạt động cho tài khoản đã xác thực.</para>
    /// </summary>
    [HttpPost("auth/login/roles")]
    [AllowAnonymous]
    [EndpointSummary("Select a login role / Chọn vai trò đăng nhập")]
    public ActionResult<ApiResult<AuthenticationResult>> SelectRole([FromBody] SelectRoleRequest request) =>
        NotImplemented<AuthenticationResult>(nameof(SelectRole));

    /// <summary>
    ///     Issues a new access token using a valid refresh token.
    /// <para>VI: Cấp access token mới bằng refresh token còn hiệu lực.</para>
    /// </summary>
    [HttpPost("auth/refresh-tokens")]
    [AllowAnonymous]
    [EndpointSummary("Refresh session tokens / Làm mới token phiên")]
    public ActionResult<ApiResult<AuthenticationResult>> RefreshTokens([FromBody] RefreshTokenRequest request) =>
        NotImplemented<AuthenticationResult>(nameof(RefreshTokens));

    /// <summary>
    ///     Ends the current session and invalidates its refresh token.
    /// <para>VI: Kết thúc phiên hiện tại và vô hiệu hóa refresh token.</para>
    /// </summary>
    [HttpPost("auth/logout")]
    [EndpointSummary("Log out / Đăng xuất")]
    public ActionResult<ApiResult<OperationResult>> Logout() =>
        NotImplemented<OperationResult>(nameof(Logout));

    /// <summary>
    ///     Sends an email containing a verification link for the account.
    /// <para>VI: Gửi email chứa liên kết xác minh tài khoản.</para>
    /// </summary>
    [HttpPost("auth/email-verification-requests")]
    [AllowAnonymous]
    [EndpointSummary("Request email verification / Yêu cầu xác minh email")]
    public ActionResult<ApiResult<OperationResult>> RequestEmailVerification([FromBody] EmailRequest request) =>
        NotImplemented<OperationResult>(nameof(RequestEmailVerification));

    /// <summary>
    ///     Confirms the email address using the token delivered by email.
    /// <para>VI: Xác nhận địa chỉ email bằng token đã nhận qua email.</para>
    /// </summary>
    [HttpPost("auth/email-verifications/confirm")]
    [AllowAnonymous]
    [EndpointSummary("Confirm email verification / Xác nhận email")]
    public ActionResult<ApiResult<OperationResult>> ConfirmEmailVerification([FromBody] AccountVerificationRequest request) =>
        NotImplemented<OperationResult>(nameof(ConfirmEmailVerification));

    /// <summary>
    ///     Sends a time-limited password-reset link to the supplied email.
    /// <para>VI: Gửi liên kết đặt lại mật khẩu có thời hạn đến email được cung cấp.</para>
    /// </summary>
    [HttpPost("auth/password-reset-requests")]
    [AllowAnonymous]
    [EndpointSummary("Request password reset / Yêu cầu đặt lại mật khẩu")]
    public ActionResult<ApiResult<OperationResult>> RequestPasswordReset([FromBody] EmailRequest request) =>
        NotImplemented<OperationResult>(nameof(RequestPasswordReset));

    /// <summary>
    ///     Sets a new password after validating the reset token.
    /// <para>VI: Đặt mật khẩu mới sau khi xác thực token đặt lại.</para>
    /// </summary>
    [HttpPost("auth/password-reset-requests/confirm")]
    [AllowAnonymous]
    [EndpointSummary("Confirm password reset / Xác nhận đặt lại mật khẩu")]
    public ActionResult<ApiResult<OperationResult>> ConfirmPasswordReset([FromBody] AccountVerificationRequest request) =>
        NotImplemented<OperationResult>(nameof(ConfirmPasswordReset));

    /// <summary>
    ///     Returns the identity and roles associated with the current access token.
    /// <para>VI: Trả về danh tính và vai trò gắn với access token hiện tại.</para>
    /// </summary>
    [HttpGet("me")]
    [EndpointSummary("Get current account / Lấy tài khoản hiện tại")]
    public ActionResult<ApiResult<AccountResult>> GetCurrentAccount() =>
        NotImplemented<AccountResult>(nameof(GetCurrentAccount));
}
