namespace TaskMind.ApplicationLayer.Models.Auth;

/// <summary>
///     Identity and roles of the signed-in account.
/// <para>VI: Thông tin tài khoản đang đăng nhập.</para>
/// </summary>
public sealed record AccountResult(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);
