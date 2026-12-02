using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record ListSkillReflectionRequestsQuery(
    Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PagedResultDto<SkillReflectionItemDto>>>;
