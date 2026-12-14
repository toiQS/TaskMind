using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to review a project revision.</summary>
public sealed record ReviewProjectRevisionCommand(
    Guid ProjectId, Guid RevisionId, ReviewProjectRevisionRequest Request)
    : IRequest<ServiceResult>;
