using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Conversations;

public sealed partial class ConversationHandlers
{
    public async Task<ServiceResult<PageResult<ChatGroupRecord>>> Handle(
        ListChatGroupsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ChatGroupRecord>>.Unauthorized();
        var source = db.Chats.AsNoTracking()
            .Where(chat => chat.Members.Any(member =>
                member.AccountId == userId && member.LeftAtUtc == null));
        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var chats = await source.Include(chat => chat.Members)
            .OrderByDescending(chat => chat.UpdateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<ChatGroupRecord>>.Success(new(
            chats.Select(MapChat).ToArray(), page, size, total));
    }
}
