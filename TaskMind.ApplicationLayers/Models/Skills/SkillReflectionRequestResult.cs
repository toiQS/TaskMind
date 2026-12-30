namespace TaskMind.ApplicationLayer.Models.Skills;

/// <summary>
///     Staff skill reflection request and the current manager review state.
/// <para>VI: Yêu cầu đánh giá kỹ năng nhân viên và trạng thái xét duyệt hiện tại
///     của quản lý.</para>
/// </summary>
public sealed record SkillReflectionRequestResult(Guid Id, Guid StaffId, string StaffName, Guid SkillId, string SkillName, string Status, string? DecisionNote);
