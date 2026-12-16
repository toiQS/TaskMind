namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Request body containing account identifiers to add to a chat group.</summary>
public sealed record AddChatMembersRequest(IReadOnlyCollection<Guid> MemberAccountIds);
