using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record SkillReflectionRequestBody(
    Guid SkillId,
    string Type,
    string? ProposedLevel,
    Guid? ProjectId,
    string EvidenceDescription,
    int? IncidentFrequency);
