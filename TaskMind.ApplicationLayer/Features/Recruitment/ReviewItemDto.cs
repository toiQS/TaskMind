using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record ReviewItemDto(
    Guid Id,
    string TargetType,
    Guid TargetId,
    Guid ReviewerAccountId,
    string ReviewerName,
    int Rating,
    string Comment,
    DateTime CreatedAtUtc);
