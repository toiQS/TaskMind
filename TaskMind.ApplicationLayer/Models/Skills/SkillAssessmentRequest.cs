namespace TaskMind.ApplicationLayer.Models.Skills;

/// <summary>
///     Requests an assessment to verify or raise a skill level.
/// <para>VI: Yêu cầu đánh giá để xác nhận hoặc nâng cấp cấp độ kỹ năng.</para>
/// </summary>
public sealed record SkillAssessmentRequest(Guid SkillId, string Description, Guid? AssessmentSubmissionId);
