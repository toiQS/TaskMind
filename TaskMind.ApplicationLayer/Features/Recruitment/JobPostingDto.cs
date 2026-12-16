namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>A job posting's details, status, company, and required skills.</summary>
public sealed record JobPostingDto(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    string Title,
    IReadOnlyCollection<Guid> RequiredSkillIds,
    string Status,
    DateTime CreatedAtUtc,
    string Description = "",
    string Location = "",
    string EmploymentType = "",
    string Position = "",
    string WorkingTime = "",
    decimal? SalaryMin = null,
    decimal? SalaryMax = null,
    string Benefits = "",
    string Requirements = "");
