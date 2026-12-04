using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record CreateChatGroupCommand(IReadOnlyCollection<Guid> MemberAccountIds)
    : IRequest<ServiceResult<Guid>>;
