namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Account record used for administration and moderation.
/// <para>VI: Bản ghi tài khoản dùng trong quản trị và kiểm duyệt.</para>
/// </summary>
public sealed record AdminAccountResult(Guid Id, string Email, string DisplayName, string Role, string Status);
