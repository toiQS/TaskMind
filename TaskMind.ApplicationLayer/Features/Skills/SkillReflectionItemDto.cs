using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record SkillReflectionItemDto(
    Guid Id,
    Guid CompanyId,
    Guid UserId,
    Guid StaffAccountId,
    Guid SkillId,
    string ReflectionType,
    string? ProposedLevel,
    string? CurrentLevelAtRequest,
    Guid? ProjectId,
    string EvidenceDescription,
    int? IncidentFrequency,
    Guid ResponsibleAccountId,
    string Status,
    Guid? AssignedTestPaperId,
    Guid? VerificationSubmissionId,
    string? ResultLevel,
    string? RejectionReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ResolvedAtUtc);
