using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to cancel a job posting.</summary>
public sealed record CancelJobPostingCommand(Guid JobPostingId, string? Reason, bool IsSystemAdmin)
    : IRequest<ServiceResult>;
