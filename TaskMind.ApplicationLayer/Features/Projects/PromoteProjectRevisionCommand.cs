using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to promote a project revision.</summary>
public sealed record PromoteProjectRevisionCommand(
    Guid ProjectId, PromoteProjectRevisionRequest Request)
    : IRequest<ServiceResult>;
