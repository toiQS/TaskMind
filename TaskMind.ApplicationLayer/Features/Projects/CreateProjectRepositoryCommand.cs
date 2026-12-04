using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record CreateProjectRepositoryCommand(Guid ProjectId, CreateProjectRepositoryRequest Request)
    : IRequest<ServiceResult<Guid>>;
