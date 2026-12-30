namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Updates an account's status, assigned roles and administrative reason.
/// <para>VI: Cập nhật trạng thái tài khoản hoặc vai trò được cấp.</para>
/// </summary>
public sealed record AdminAccountUpdateRequest(string Status, IReadOnlyList<string> Roles, string Reason);
