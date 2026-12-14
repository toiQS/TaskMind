using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to assign a test paper to a skill reflection request.</summary>
public sealed record AssignReflectionTestPaperCommand(Guid RequestId, Guid TestPaperId)
    : IRequest<ServiceResult>;
