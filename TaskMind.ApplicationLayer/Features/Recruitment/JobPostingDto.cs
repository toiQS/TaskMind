namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record JobPostingDto(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    string Title,
    IReadOnlyCollection<Guid> RequiredSkillIds,
    string Status,
    DateTime CreatedAtUtc);
