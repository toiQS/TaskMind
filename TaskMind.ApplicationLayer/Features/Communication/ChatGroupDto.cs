namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record ChatGroupDto(Guid Id, IReadOnlyCollection<Guid> MemberAccountIds, DateTime CreatedAtUtc);
