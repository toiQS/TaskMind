namespace TaskMind.ApplicationLayer.Models.Skills;

/// <summary>
///     Adds a skill to a profile or proposes a new skill.
/// <para>VI: Thêm kỹ năng vào hồ sơ hoặc đề xuất kỹ năng mới.</para>
/// </summary>
public sealed record SkillRequest(Guid? SkillId, string Name, string Level, string Evidence);
