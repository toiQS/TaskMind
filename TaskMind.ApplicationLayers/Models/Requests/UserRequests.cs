using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Experience
/// <summary>
///     Fields used to create or update a personal experience entry.
/// <para>VI: Tạo hoặc cập nhật một mục kinh nghiệm cá nhân.</para>
/// </summary>
public sealed record ExperienceRequest(string Title, string Organization, DateOnly StartedOn, DateOnly? EndedOn, string Description);
#endregion

#region Update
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
#endregion
