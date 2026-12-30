namespace TaskMind.ApplicationLayer.Models.Skills;

/// <summary>
///     Proposes a new skill for the platform taxonomy.
/// <para>VI: Đề xuất một kỹ năng mới cho hệ thống danh mục của nền tảng.</para>
/// </summary>
public sealed record SkillProposalRequest(string Name, string Description, string Category);
