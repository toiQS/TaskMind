using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to publish a job posting.</summary>
public sealed record PublishJobPostingCommand(Guid JobPostingId) : IRequest<ServiceResult>;
