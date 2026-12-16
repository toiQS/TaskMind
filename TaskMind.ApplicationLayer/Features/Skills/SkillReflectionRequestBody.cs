namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Evidence and context for requesting a skill reflection review.</summary>
public sealed record SkillReflectionRequestBody(
    Guid SkillId,
    string Type,
    string? ProposedLevel,
    Guid? ProjectId,
    string EvidenceDescription,
    int? IncidentFrequency);
