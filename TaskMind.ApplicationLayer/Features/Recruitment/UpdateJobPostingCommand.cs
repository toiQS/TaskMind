using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to update a job posting.</summary>
public sealed record UpdateJobPostingCommand(Guid JobPostingId, JobPostingRequest Request)
    : IRequest<ServiceResult>;
