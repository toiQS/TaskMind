using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Criteria for retrieving reviews for a target.</summary>
public sealed record ListReviewsQuery(ReviewTargetType TargetType, Guid TargetId, int Page, int PageSize)
    : IRequest<ServiceResult<ReviewPageDto>>;
