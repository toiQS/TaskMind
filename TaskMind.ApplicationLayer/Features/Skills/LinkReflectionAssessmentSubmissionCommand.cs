using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record LinkReflectionAssessmentSubmissionCommand(Guid RequestId, Guid SubmissionId)
    : IRequest<ServiceResult>;
