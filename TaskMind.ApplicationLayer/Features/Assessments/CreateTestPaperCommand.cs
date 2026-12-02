using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record CreateTestPaperCommand(
    TestOwnerType OwnerType,
    Guid OwnerId,
    string Title,
    int DurationMinutes) : IRequest<ServiceResult<TestPaperDto>>;
