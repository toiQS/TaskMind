using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Skill
/// <summary>
///     Skill-level review request with its skill, evidence and decision state.
/// <para>VI: Yêu cầu xét cấp độ kỹ năng cùng kỹ năng, minh chứng và trạng thái quyết định.</para>
/// </summary>
public sealed record SkillLevelRequestResult(Guid Id, Guid SkillId, string SkillName, string RequestedLevel, string Status, string? DecisionNote);

/// <summary>
///     Staff skill reflection request and the current manager review state.
/// <para>VI: Yêu cầu đánh giá kỹ năng nhân viên và trạng thái xét duyệt hiện tại
///     của quản lý.</para>
/// </summary>
public sealed record SkillReflectionRequestResult(Guid Id, Guid StaffId, string StaffName, Guid SkillId, string SkillName, string Status, string? DecisionNote);

/// <summary>
///     A user's skill and its current level.
/// <para>VI: Kỹ năng của người dùng cùng cấp độ hiện tại.</para>
/// </summary>
public sealed record SkillResult(Guid Id, string Name, string Level, string Category);
#endregion
