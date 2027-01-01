using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record ListAuditLogsQuery(Guid? ActorId, string? EntityType, DateTimeOffset? From,
    DateTimeOffset? To, int Page, int PageSize) : IRequest<ServiceResult<PageResult<AuditLogItemDto>>>;
