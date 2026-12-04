namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record JobApplicationItemDto(
    Guid Id,
    Guid JobPostingId,
    Guid UserId,
    string ApplicantName,
    string Status,
    DateTime AppliedAtUtc);
