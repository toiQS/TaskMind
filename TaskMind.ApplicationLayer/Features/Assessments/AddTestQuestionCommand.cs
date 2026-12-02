using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record AddTestQuestionCommand(
    Guid TestPaperId, string Prompt, IReadOnlyCollection<string> Options,
    int CorrectOptionIndex, decimal Points) : IRequest<ServiceResult<TestQuestionDto>>;
