using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to change a project status.</summary>
public sealed record ProjectStatusCommand(Guid ProjectId, ProjectStatus Status, bool Force, string? Reason)
    : IRequest<ServiceResult>;
