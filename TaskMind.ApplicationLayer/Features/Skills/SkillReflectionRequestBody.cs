namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record SkillReflectionRequestBody(
    Guid SkillId,
    string Type,
    string? ProposedLevel,
    Guid? ProjectId,
    string EvidenceDescription,
    int? IncidentFrequency);
