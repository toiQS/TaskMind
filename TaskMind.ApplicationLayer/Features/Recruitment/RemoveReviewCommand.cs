using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record RemoveReviewCommand(Guid ReviewId, string? Reason) : IRequest<ServiceResult>;
