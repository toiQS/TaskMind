using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Changes the title and time limit of a test paper.</summary>
public sealed record UpdateTestPaperCommand(
    Guid TestPaperId,
    string Title,
    int DurationMinutes,
    string Description = "",
    string Category = "",
    DateTimeOffset? DueAtUtc = null)
    : IRequest<ServiceResult<TestPaperDto>>;
