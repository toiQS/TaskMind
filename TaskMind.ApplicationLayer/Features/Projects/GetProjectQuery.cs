using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record GetProjectQuery(Guid ProjectId) : IRequest<ServiceResult<ProjectDto>>;
