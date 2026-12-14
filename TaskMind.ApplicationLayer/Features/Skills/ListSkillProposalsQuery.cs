using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Criteria for retrieving proposed skills and their review status.</summary>
public sealed record ListSkillProposalsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PagedResultDto<SkillProposalItemDto>>>;
