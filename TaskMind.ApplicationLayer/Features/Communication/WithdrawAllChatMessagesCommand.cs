using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Withdraws all messages in the specified chat group.</summary>
public sealed record WithdrawAllChatMessagesCommand(Guid GroupId) : IRequest<ServiceResult>;
