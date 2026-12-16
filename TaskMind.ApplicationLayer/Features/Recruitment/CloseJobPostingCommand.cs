using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to close a job posting to applications.</summary>
public sealed record CloseJobPostingCommand(Guid JobPostingId) : IRequest<ServiceResult>;
