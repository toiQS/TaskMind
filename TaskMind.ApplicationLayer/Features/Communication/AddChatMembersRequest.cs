namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AddChatMembersRequest(IReadOnlyCollection<Guid> MemberAccountIds);
