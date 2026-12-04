using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AddChatMembersCommand(Guid GroupId, IReadOnlyCollection<Guid> MemberAccountIds)
    : IRequest<ServiceResult>;
