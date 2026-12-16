using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Starts a submission for the specified test paper.</summary>
public sealed record CreateSubmissionCommand(Guid TestPaperId) : IRequest<ServiceResult<SubmissionDto>>;
