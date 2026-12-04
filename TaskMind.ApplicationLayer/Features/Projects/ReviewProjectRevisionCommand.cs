using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ReviewProjectRevisionCommand(
    Guid ProjectId, Guid RevisionId, ReviewProjectRevisionRequest Request)
    : IRequest<ServiceResult>;
