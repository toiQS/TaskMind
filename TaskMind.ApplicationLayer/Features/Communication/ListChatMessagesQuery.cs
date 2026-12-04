using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record ListChatMessagesQuery(Guid GroupId, DateTimeOffset? Before, int PageSize)
    : IRequest<ServiceResult<ChatMessagesPageDto>>;
