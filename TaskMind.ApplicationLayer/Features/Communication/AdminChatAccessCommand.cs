using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Requests a system administrator's access to a group's chat history.</summary>
public sealed record AdminChatAccessCommand(
    Guid GroupId, string Reason, DateTimeOffset? Before, int PageSize)
    : IRequest<ServiceResult<AdminChatAccessDto>>;
