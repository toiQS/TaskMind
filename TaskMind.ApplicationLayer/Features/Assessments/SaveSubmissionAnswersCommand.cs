using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Saves a learner's selected answers for an in-progress submission.</summary>
public sealed record SaveSubmissionAnswersCommand(
    Guid SubmissionId, IReadOnlyCollection<SubmissionAnswerInput> Answers)
    : IRequest<ServiceResult>;
