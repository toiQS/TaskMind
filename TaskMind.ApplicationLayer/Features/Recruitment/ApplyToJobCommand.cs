using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record ApplyToJobCommand(Guid JobPostingId) : IRequest<ServiceResult<Guid>>;
