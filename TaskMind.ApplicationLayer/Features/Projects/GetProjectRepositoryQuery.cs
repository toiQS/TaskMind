using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record GetProjectRepositoryQuery(Guid ProjectId)
    : IRequest<ServiceResult<ProjectRepositoryDto>>;
