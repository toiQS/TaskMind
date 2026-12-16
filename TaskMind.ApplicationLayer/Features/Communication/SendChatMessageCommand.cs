using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Sends a message to a chat group.</summary>
public sealed record SendChatMessageCommand(Guid GroupId, string Content)
    : IRequest<ServiceResult<Guid>>;
