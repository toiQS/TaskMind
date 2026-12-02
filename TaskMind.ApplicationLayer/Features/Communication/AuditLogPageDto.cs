using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AuditLogPageDto(
    IReadOnlyCollection<AuditLogItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
