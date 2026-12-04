using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record SendChatMessageCommand(Guid GroupId, string Content)
    : IRequest<ServiceResult<Guid>>;
