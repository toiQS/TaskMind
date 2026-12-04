using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ListRevisionPromotionsQuery(Guid ProjectId, int Page, int PageSize)
    : IRequest<ServiceResult<RevisionPromotionPageDto>>;
