namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Exposes a chat group's identifier, members, and creation time.</summary>
public sealed record ChatGroupDto(Guid Id, IReadOnlyCollection<Guid> MemberAccountIds, DateTime CreatedAtUtc);
