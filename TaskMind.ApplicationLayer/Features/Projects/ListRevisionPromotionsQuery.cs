using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query to list revision promotions.</summary>
public sealed record ListRevisionPromotionsQuery(Guid ProjectId, int Page, int PageSize)
    : IRequest<ServiceResult<RevisionPromotionPageDto>>;
