using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Requests a page of chat groups visible to the current account.</summary>
public sealed record ListChatGroupsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<ChatGroupPageDto>>;
