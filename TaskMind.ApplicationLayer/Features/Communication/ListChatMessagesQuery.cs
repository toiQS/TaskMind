using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Requests the newest messages in a group, optionally before a timestamp.</summary>
public sealed record ListChatMessagesQuery(Guid GroupId, DateTimeOffset? Before, int PageSize)
    : IRequest<ServiceResult<ChatMessagesPageDto>>;
