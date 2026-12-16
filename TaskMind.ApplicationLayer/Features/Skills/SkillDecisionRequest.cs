namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Optional reason accompanying a skill workflow decision.</summary>
public sealed record SkillDecisionRequest(string? Reason);
