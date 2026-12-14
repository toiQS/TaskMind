using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Adds a scored, multiple-choice question to a test paper.</summary>
public sealed record AddTestQuestionCommand(
    Guid TestPaperId, string Prompt, IReadOnlyCollection<string> Options,
    int CorrectOptionIndex, decimal Points) : IRequest<ServiceResult<TestQuestionDto>>;
