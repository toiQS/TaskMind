using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectRepositoryDto(
    Guid Id,
    Guid ProjectId,
    string StorageProvider,
    string StorageRootRef,
    long TotalSize,
    IReadOnlyCollection<ProjectEnvironmentDto> Environments);
