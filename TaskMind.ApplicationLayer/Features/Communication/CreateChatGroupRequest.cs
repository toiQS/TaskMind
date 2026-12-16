namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Request body listing the initial members of a chat group.</summary>
public sealed record CreateChatGroupRequest(IReadOnlyCollection<Guid> MemberAccountIds);
