using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record AssignReflectionTestPaperCommand(Guid RequestId, Guid TestPaperId)
    : IRequest<ServiceResult>;
