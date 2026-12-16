using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to create a company job posting.</summary>
public sealed record CreateJobPostingCommand(Guid CompanyId, JobPostingRequest Request)
    : IRequest<ServiceResult<Guid>>;
