using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record CloseJobPostingCommand(Guid JobPostingId) : IRequest<ServiceResult>;
