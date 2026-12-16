using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to forcibly remove a project member.</summary>
public sealed record ForceRemoveProjectMemberCommand(Guid ProjectId, Guid MemberId, string? Reason)
    : IRequest<ServiceResult>;
