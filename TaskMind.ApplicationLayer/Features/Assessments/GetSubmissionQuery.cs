using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record GetSubmissionQuery(Guid SubmissionId) : IRequest<ServiceResult<SubmissionDto>>;
