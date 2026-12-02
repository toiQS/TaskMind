using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectMemberDto(
    Guid Id,
    Guid AccountId,
    string DisplayName,
    string Role,
    bool IsActive,
    DateTime JoinedAt,
    DateTime? LeftAt);
