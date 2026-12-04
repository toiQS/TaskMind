namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record SkillLevelUpRequestBody(Guid SkillId, string RequestType, Guid? ApproverAccountId);
