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
    public async Task<ServiceResult<ChatGroupRecord>> Handle(GetChatGroupQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ChatGroupRecord>.Unauthorized();
        var chat = await db.Chats.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == query.ChatId, ct);
        if (chat is null) return ServiceResult<ChatGroupRecord>.NotFound("Không tìm thấy hội thoại.");
        if (!chat.MemberIds.Contains(userId))
            return ServiceResult<ChatGroupRecord>.Forbidden("Bạn không thuộc hội thoại này.");
        return ServiceResult<ChatGroupRecord>.Success(MapChat(chat));
    }
}
