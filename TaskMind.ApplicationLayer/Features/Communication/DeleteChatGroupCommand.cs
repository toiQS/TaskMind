using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record DeleteChatGroupCommand(Guid GroupId) : IRequest<ServiceResult>;
