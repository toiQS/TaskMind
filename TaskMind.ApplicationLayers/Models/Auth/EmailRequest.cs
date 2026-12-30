namespace TaskMind.ApplicationLayer.Models.Auth;

/// <summary>
///     Email address that receives a verification or password-reset link.
/// <para>VI: Email nhận liên kết xác minh hoặc đặt lại mật khẩu.</para>
/// </summary>
public sealed record EmailRequest(string Email);
