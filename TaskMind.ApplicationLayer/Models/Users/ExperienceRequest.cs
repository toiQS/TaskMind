namespace TaskMind.ApplicationLayer.Models.Users;

/// <summary>
///     Fields used to create or update a personal experience entry.
/// <para>VI: Tạo hoặc cập nhật một mục kinh nghiệm cá nhân.</para>
/// </summary>
public sealed record ExperienceRequest(string Title, string Organization, DateOnly StartedOn, DateOnly? EndedOn, string Description);
