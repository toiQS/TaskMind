using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Submits a completed assessment attempt for grading.</summary>
public sealed record SubmitSubmissionCommand(Guid SubmissionId) : IRequest<ServiceResult<SubmissionDto>>;
