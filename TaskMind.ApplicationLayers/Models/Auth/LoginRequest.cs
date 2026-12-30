namespace TaskMind.ApplicationLayer.Models.Auth;

/// <summary>
///     Account sign-in credentials and the remember-session option.
/// <para>VI: Thông tin đăng nhập của tài khoản.</para>
/// </summary>
public sealed record LoginRequest(string Email, string Password, bool RememberMe);
