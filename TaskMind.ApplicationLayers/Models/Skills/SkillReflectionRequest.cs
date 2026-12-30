namespace TaskMind.ApplicationLayer.Models.Skills;

/// <summary>
///     Requests a manager or teacher to review evidence for a staff member's skill.
/// <para>VI: Yêu cầu quản lý hoặc giáo viên xem xét minh chứng kỹ năng của nhân viên.</para>
/// </summary>
public sealed record SkillReflectionRequest(Guid StaffId, Guid SkillId, string Evidence, string Message);
