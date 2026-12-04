using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Assessments;

internal sealed record AssessmentAccount(Guid AccountId, Guid? UserId, Account Account);
