namespace TaskMind.ApplicationLayer.Models.Users;

/// <summary>
///     Editable fields for a personal profile.
/// <para>VI: Các trường hồ sơ cá nhân có thể cập nhật.</para>
/// </summary>
public sealed record UpdateProfileRequest(
    string DisplayName,
    string Phone,
    string Headline,
    string Biography,
    string Location);
