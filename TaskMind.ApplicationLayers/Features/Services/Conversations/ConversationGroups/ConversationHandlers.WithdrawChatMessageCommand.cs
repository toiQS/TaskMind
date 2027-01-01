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
    public async Task<ServiceResult> Handle(WithdrawChatMessageCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var chat = await db.Chats.Include(item => item.Members).Include(item => item.Messages)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy hội thoại.");
        if (!chat.MemberIds.Contains(userId))
            return ServiceResult.Forbidden("Bạn không thuộc hội thoại này.");
        var message = chat.Messages.SingleOrDefault(item => item.Id == command.MessageId);
        if (message is null) return ServiceResult.NotFound("Không tìm thấy tin nhắn.");
        var result = message.Withdraw(userId);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }
}
