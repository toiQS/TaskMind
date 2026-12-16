using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Assigns a score to a submitted assessment.</summary>
public sealed record GradeSubmissionCommand(Guid SubmissionId, decimal Score)
    : IRequest<ServiceResult<SubmissionDto>>;
