using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record UpdateTestPaperCommand(Guid TestPaperId, string Title, int DurationMinutes)
    : IRequest<ServiceResult<TestPaperDto>>;
