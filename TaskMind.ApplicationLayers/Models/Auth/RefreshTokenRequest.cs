namespace TaskMind.ApplicationLayer.Models.Auth;

/// <summary>
///     Refresh token used to renew an authenticated session.
/// <para>VI: Token làm mới phiên đăng nhập.</para>
/// </summary>
public sealed record RefreshTokenRequest(string RefreshToken);
