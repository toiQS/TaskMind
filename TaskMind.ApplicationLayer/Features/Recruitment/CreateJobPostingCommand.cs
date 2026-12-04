using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record CreateJobPostingCommand(Guid CompanyId, JobPostingRequest Request)
    : IRequest<ServiceResult<Guid>>;
