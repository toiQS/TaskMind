using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Requests the details of a single submission.</summary>
public sealed record GetSubmissionQuery(Guid SubmissionId) : IRequest<ServiceResult<SubmissionDto>>;
