namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Skill identifiers to associate as related skills.</summary>
public sealed record RelatedSkillsRequest(IReadOnlyCollection<Guid> SkillIds);
