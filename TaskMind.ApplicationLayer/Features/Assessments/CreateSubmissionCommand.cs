using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record CreateSubmissionCommand(Guid TestPaperId) : IRequest<ServiceResult<SubmissionDto>>;
