using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record WithdrawChatMessageCommand(Guid GroupId, Guid MessageId)
    : IRequest<ServiceResult>;
