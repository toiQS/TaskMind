using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record SaveSubmissionAnswersCommand(
    Guid SubmissionId, IReadOnlyCollection<SubmissionAnswerInput> Answers)
    : IRequest<ServiceResult>;
