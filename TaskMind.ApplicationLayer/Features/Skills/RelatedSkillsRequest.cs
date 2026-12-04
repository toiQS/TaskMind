namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record RelatedSkillsRequest(IReadOnlyCollection<Guid> SkillIds);
