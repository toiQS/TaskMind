using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to change a project member role.</summary>
public sealed record ChangeProjectMemberRoleCommand(Guid ProjectId, Guid MemberId, string Role)
    : IRequest<ServiceResult>;
