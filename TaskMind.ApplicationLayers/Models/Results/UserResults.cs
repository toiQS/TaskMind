using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Experience
/// <summary>
///     A user's education or work experience record.
/// <para>VI: Thông tin kinh nghiệm học tập hoặc làm việc của người dùng.</para>
/// </summary>
public sealed record ExperienceResult(Guid Id, string Title, string Organization, DateOnly StartedOn, DateOnly? EndedOn, string Description);
#endregion

#region Notification
/// <summary>
///     A notification delivered to the user's inbox.
/// <para>VI: Thông báo trong hộp thư của người dùng.</para>
/// </summary>
public sealed record NotificationResult(Guid Id, string Title, string Message, DateTimeOffset CreatedAt, bool IsRead, string? Link);
#endregion

#region Profile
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
#endregion
