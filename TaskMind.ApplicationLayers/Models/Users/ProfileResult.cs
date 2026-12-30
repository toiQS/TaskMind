namespace TaskMind.ApplicationLayer.Models.Users;

/// <summary>
///     Personal profile details displayed and edited in the app.
/// <para>VI: Thông tin hồ sơ cá nhân hiển thị và chỉnh sửa trong app.</para>
/// </summary>
public sealed record ProfileResult(
    Guid UserId,
    string DisplayName,
    string Email,
    string Phone,
    string Headline,
    string Biography,
    string Location);
