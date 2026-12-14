using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to link an assessment submission to a skill reflection request.</summary>
public sealed record LinkReflectionAssessmentSubmissionCommand(Guid RequestId, Guid SubmissionId)
    : IRequest<ServiceResult>;
