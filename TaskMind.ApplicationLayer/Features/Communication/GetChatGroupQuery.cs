using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Requests the details of a chat group.</summary>
public sealed record GetChatGroupQuery(Guid GroupId) : IRequest<ServiceResult<ChatGroupDto>>;
