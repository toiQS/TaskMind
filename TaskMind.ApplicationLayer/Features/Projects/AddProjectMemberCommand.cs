using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to add a project member.</summary>
public sealed record AddProjectMemberCommand(Guid ProjectId, Guid AccountId, string Role)
    : IRequest<ServiceResult>;
