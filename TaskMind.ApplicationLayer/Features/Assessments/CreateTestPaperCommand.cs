using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Creates a test paper for its specified owner.</summary>
public sealed record CreateTestPaperCommand(
    TestOwnerType OwnerType,
    Guid OwnerId,
    string Title,
    int DurationMinutes,
    string Description = "",
    string Category = "",
    DateTimeOffset? DueAtUtc = null) : IRequest<ServiceResult<TestPaperDto>>;
