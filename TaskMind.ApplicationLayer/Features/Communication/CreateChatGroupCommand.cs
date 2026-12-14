using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Creates a chat group with the specified initial members.</summary>
public sealed record CreateChatGroupCommand(IReadOnlyCollection<Guid> MemberAccountIds)
    : IRequest<ServiceResult<Guid>>;
