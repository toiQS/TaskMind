namespace TaskMind.ApplicationLayer.Models.Skills;

/// <summary>
///     Skill-level review request with its skill, evidence and decision state.
/// <para>VI: Yêu cầu xét cấp độ kỹ năng cùng kỹ năng, minh chứng và trạng thái quyết định.</para>
/// </summary>
public sealed record SkillLevelRequestResult(Guid Id, Guid SkillId, string SkillName, string RequestedLevel, string Status, string? DecisionNote);
