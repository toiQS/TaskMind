namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record SkillProposalItemDto(
    Guid Id, string Name, string Category, string SuggestedBy, string Status);
