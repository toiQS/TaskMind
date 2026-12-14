namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>A job application summary, including applicant and status details.</summary>
public sealed record JobApplicationItemDto(
    Guid Id,
    Guid JobPostingId,
    Guid UserId,
    string ApplicantName,
    string Status,
    DateTime AppliedAtUtc);
