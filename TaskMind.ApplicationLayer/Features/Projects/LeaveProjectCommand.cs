using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to leave a project.</summary>
public sealed record LeaveProjectCommand(Guid ProjectId, Guid MemberId)
    : IRequest<ServiceResult>;
