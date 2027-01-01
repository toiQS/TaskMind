using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Skill
/// <summary>
///     Requests an assessment to verify or raise a skill level.
/// <para>VI: Yêu cầu đánh giá để xác nhận hoặc nâng cấp cấp độ kỹ năng.</para>
/// </summary>
public sealed record SkillAssessmentRequest(Guid SkillId, string Description, Guid? AssessmentSubmissionId);

public sealed record SkillLevelUpRequestBody(Guid SkillId, string Evidence, Guid? AssessmentSubmissionId);

/// <summary>
///     Proposes a new skill for the platform taxonomy.
/// <para>VI: Đề xuất một kỹ năng mới cho hệ thống danh mục của nền tảng.</para>
/// </summary>
public sealed record SkillProposalRequest(string Name, string Description, string Category);

/// <summary>
///     Requests a manager or teacher to review evidence for a staff member's skill.
/// <para>VI: Yêu cầu quản lý hoặc giáo viên xem xét minh chứng kỹ năng của nhân viên.</para>
/// </summary>
public sealed record SkillReflectionRequest(Guid StaffId, Guid SkillId, string Evidence, string Message);
public sealed record SkillReflectionAssessmentRequest(Guid TestPaperId);

/// <summary>
///     Adds a skill to a profile or proposes a new skill.
/// <para>VI: Thêm kỹ năng vào hồ sơ hoặc đề xuất kỹ năng mới.</para>
/// </summary>
public sealed record SkillRequest(Guid? SkillId, string Name, string Level, string Evidence);
#endregion
