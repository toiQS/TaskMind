using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record GetChatGroupQuery(Guid GroupId) : IRequest<ServiceResult<ChatGroupDto>>;
