using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to apply to a job posting.</summary>
public sealed record ApplyToJobCommand(
    Guid JobPostingId, string ResumeReference, string? CoverLetter)
    : IRequest<ServiceResult<JobApplicationItemDto>>;
