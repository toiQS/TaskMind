namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Proposed skill name and category submitted for review.</summary>
public sealed record SkillProposalRequest(string Name, string Category);
