namespace TaskMind.ApplicationLayer.Models.Users;

/// <summary>
///     A user's education or work experience record.
/// <para>VI: Thông tin kinh nghiệm học tập hoặc làm việc của người dùng.</para>
/// </summary>
public sealed record ExperienceResult(Guid Id, string Title, string Organization, DateOnly StartedOn, DateOnly? EndedOn, string Description);
