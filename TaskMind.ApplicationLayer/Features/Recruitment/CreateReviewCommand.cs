using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record CreateReviewCommand(CreateReviewRequest Request) : IRequest<ServiceResult<Guid>>;
