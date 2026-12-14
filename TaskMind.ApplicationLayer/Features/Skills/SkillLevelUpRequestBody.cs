namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Skill, request type, and optional approver for a level-up request.</summary>
public sealed record SkillLevelUpRequestBody(Guid SkillId, string RequestType, Guid? ApproverAccountId);
