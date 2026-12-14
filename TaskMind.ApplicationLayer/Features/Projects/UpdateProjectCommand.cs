using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to update a project.</summary>
public sealed record UpdateProjectCommand(Guid ProjectId, string Title, string Description)
    : IRequest<ServiceResult>;
