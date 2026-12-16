namespace TaskMind.ApplicationLayer.Models.Skills;

/// <summary>
///     A user's skill and its current level.
/// <para>VI: Kỹ năng của người dùng cùng cấp độ hiện tại.</para>
/// </summary>
public sealed record SkillResult(Guid Id, string Name, string Level, string Category);
