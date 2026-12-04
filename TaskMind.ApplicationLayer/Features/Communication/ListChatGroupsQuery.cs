using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

public sealed record ListChatGroupsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<ChatGroupPageDto>>;
