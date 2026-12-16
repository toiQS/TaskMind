using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to remove a review.</summary>
public sealed record RemoveReviewCommand(Guid ReviewId, string? Reason) : IRequest<ServiceResult>;
