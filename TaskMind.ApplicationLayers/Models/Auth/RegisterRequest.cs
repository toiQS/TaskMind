namespace TaskMind.ApplicationLayer.Models.Auth;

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
