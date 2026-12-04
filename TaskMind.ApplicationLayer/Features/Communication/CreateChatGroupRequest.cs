namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record CreateChatGroupRequest(IReadOnlyCollection<Guid> MemberAccountIds);
