using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Requests a page of audit logs, optionally filtered by actor, action, or time range.</summary>
public sealed record ListAuditLogsQuery(
    Guid? ActorId,
    string? Action,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page,
    int PageSize) : IRequest<ServiceResult<AuditLogPageDto>>;
