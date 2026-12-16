using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to create a project.</summary>
public sealed record CreateProjectCommand(ProjectRequest Request) : IRequest<ServiceResult<Guid>>;
