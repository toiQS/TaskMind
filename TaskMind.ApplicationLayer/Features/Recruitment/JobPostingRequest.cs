namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Job posting details used when creating or updating a posting.</summary>
public sealed record JobPostingRequest(
    string Title,
    IReadOnlyCollection<Guid>? RequiredSkillIds,
    string Description = "",
    string Location = "",
    string EmploymentType = "",
    string Position = "",
    string WorkingTime = "",
    decimal? SalaryMin = null,
    decimal? SalaryMax = null,
    string Benefits = "",
    string Requirements = "");
