using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record PublishJobPostingCommand(Guid JobPostingId) : IRequest<ServiceResult>;
