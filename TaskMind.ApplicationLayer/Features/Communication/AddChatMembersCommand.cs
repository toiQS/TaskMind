using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Adds the specified accounts to a chat group.</summary>
public sealed record AddChatMembersCommand(Guid GroupId, IReadOnlyCollection<Guid> MemberAccountIds)
    : IRequest<ServiceResult>;
