using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record UpdateProjectCommand(Guid ProjectId, string Title, string Description)
    : IRequest<ServiceResult>;
