using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectWorkspaceDto(
    Guid Id,
    string DeviceName,
    string Environment,
    Guid? BaseRevisionId,
    string Status,
    DateTimeOffset LastSyncedAtUtc);
