using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record CancelJobPostingCommand(Guid JobPostingId, string? Reason, bool IsSystemAdmin)
    : IRequest<ServiceResult>;
