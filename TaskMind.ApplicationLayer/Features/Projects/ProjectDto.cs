using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectDto(
    Guid Id,
    string Title,
    string Description,
    string SourceType,
    Guid? OwningEntityId,
    bool IsExchangeProject,
    string Status,
    int ActiveMemberCount,
    DateTime CreatedAtUtc);
