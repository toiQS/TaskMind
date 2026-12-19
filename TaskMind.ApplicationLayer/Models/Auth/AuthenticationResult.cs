namespace TaskMind.ApplicationLayer.Models.Auth;

/// <summary>
///     Session details returned after successful authentication.
/// <para>VI: Thông tin phiên đăng nhập trả về sau khi xác thực.</para>
/// </summary>
public sealed record AuthenticationResult(
    Guid AccountId,
    string DisplayName,
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    IReadOnlyList<string> Roles,
    bool RequiresRoleSelection = false,
    string? SelectionToken = null,
    Guid? OrganizationId = null,
    string? DepartmentRole = null,
    bool CanManageRecruitment = false,
    string Email = "",
    DateTimeOffset RefreshTokenExpiresAtUtc = default);
