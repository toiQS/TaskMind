namespace TaskMind.ApplicationLayer.Models.Auth;

/// <summary>
///     Verification token and optional new password used to complete an account request.
/// <para>VI: Mã xác minh và mật khẩu mới dùng để hoàn tất yêu cầu tài khoản.</para>
/// </summary>
public sealed record AccountVerificationRequest(string Token, string? NewPassword, string Email = "");
