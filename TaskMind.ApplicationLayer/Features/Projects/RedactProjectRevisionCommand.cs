using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record RedactProjectRevisionCommand(
    Guid ProjectId, Guid RevisionId, RedactProjectRevisionRequest Request)
    : IRequest<ServiceResult>;
