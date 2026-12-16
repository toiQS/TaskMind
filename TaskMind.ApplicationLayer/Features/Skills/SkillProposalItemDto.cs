namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>A proposed skill and its review status.</summary>
public sealed record SkillProposalItemDto(
    Guid Id, string Name, string Category, string SuggestedBy, string Status);
