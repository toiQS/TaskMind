using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Account
/// <summary>
///     Identity and roles of the signed-in account.
/// <para>VI: Thông tin tài khoản đang đăng nhập.</para>
/// </summary>
public sealed record AccountResult(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);
#endregion

#region Authentication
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
    DateTimeOffset? RefreshTokenExpiresAtUtc = null);
#endregion
