using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record WithdrawAllChatMessagesCommand(Guid GroupId) : IRequest<ServiceResult>;
