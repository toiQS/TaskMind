namespace TaskMind.ApplicationLayer.Models.Auth;

/// <summary>
///     Role selected after sign-in when an account has multiple roles.
/// <para>VI: Vai trò được chọn sau khi đăng nhập nếu tài khoản có nhiều vai trò.</para>
/// </summary>
public sealed record SelectRoleRequest(string Role, string SelectionToken = "");
