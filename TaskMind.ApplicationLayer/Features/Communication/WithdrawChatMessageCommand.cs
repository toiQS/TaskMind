using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Withdraws one message from a chat group.</summary>
public sealed record WithdrawChatMessageCommand(Guid GroupId, Guid MessageId)
    : IRequest<ServiceResult>;
