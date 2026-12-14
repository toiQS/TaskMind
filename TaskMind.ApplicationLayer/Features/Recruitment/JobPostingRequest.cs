namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Title and required skill identifiers for creating or updating a posting.</summary>
public sealed record JobPostingRequest(string Title, IReadOnlyCollection<Guid>? RequiredSkillIds);
