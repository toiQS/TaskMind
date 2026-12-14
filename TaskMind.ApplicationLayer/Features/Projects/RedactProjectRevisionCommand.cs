using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to redact a project revision.</summary>
public sealed record RedactProjectRevisionCommand(
    Guid ProjectId, Guid RevisionId, RedactProjectRevisionRequest Request)
    : IRequest<ServiceResult>;
