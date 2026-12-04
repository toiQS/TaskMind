using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record ListSkillReflectionRequestsQuery(
    Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PagedResultDto<SkillReflectionItemDto>>>;
