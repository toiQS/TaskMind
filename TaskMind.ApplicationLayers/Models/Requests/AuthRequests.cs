using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Account
/// <summary>
///     Verification token and optional new password used to complete an account request.
/// <para>VI: Mã xác minh và mật khẩu mới dùng để hoàn tất yêu cầu tài khoản.</para>
/// </summary>
public sealed record AccountVerificationRequest(string Token, string? NewPassword, string Email = "");
#endregion

#region Email
/// <summary>
///     Email address that receives a verification or password-reset link.
/// <para>VI: Email nhận liên kết xác minh hoặc đặt lại mật khẩu.</para>
/// </summary>
public sealed record EmailRequest(string Email);
#endregion

#region Login
/// <summary>
///     Account sign-in credentials and the remember-session option.
/// <para>VI: Thông tin đăng nhập của tài khoản.</para>
/// </summary>
public sealed record LoginRequest(string Email, string Password, bool RememberMe);
#endregion

#region Refresh
/// <summary>
///     Refresh token used to renew an authenticated session.
/// <para>VI: Token làm mới phiên đăng nhập.</para>
/// </summary>
public sealed record RefreshTokenRequest(string RefreshToken);
#endregion

#region Register
/// <summary>
///     Credentials and profile details used to register an account.
/// <para>VI: Thông tin xác thực để đăng ký tài khoản.</para>
/// </summary>
public sealed record RegisterRequest(
    string Email,
    string Password,
    string DisplayName,
    string AccountType,
    string CitizenId = "");
#endregion

#region Select
/// <summary>
///     Role selected after sign-in when an account has multiple roles.
/// <para>VI: Vai trò được chọn sau khi đăng nhập nếu tài khoản có nhiều vai trò.</para>
/// </summary>
public sealed record SelectRoleRequest(string Role, string SelectionToken = "");
#endregion
