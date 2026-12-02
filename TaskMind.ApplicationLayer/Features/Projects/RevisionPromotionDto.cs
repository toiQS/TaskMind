using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record RevisionPromotionDto(
    Guid RevisionId,
    string Environment,
    Guid ResponsibleAccountId,
    DateTimeOffset PromotedAtUtc);
