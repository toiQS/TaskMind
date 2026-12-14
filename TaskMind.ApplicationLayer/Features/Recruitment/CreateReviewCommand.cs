using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to create a review for a target.</summary>
public sealed record CreateReviewCommand(CreateReviewRequest Request) : IRequest<ServiceResult<Guid>>;
