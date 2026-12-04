using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record AdminChatAccessCommand(
    Guid GroupId, string Reason, DateTimeOffset? Before, int PageSize)
    : IRequest<ServiceResult<AdminChatAccessDto>>;
