namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>A job posting's details, status, company, and required skills.</summary>
public sealed record JobPostingDto(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    string Title,
    IReadOnlyCollection<Guid> RequiredSkillIds,
    string Status,
    DateTime CreatedAtUtc);
