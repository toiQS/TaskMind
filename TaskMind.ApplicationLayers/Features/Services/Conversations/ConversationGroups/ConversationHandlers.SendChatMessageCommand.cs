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
    public async Task<ServiceResult<ChatMessageRecord>> Handle(
        SendChatMessageCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ChatMessageRecord>.Unauthorized();
        if (command.Attachments is { Count: > 1 })
            return ServiceResult<ChatMessageRecord>.Failure("Mỗi tin nhắn chỉ hỗ trợ một tệp đính kèm.");
        var chat = await db.Chats.Include(item => item.Members).Include(item => item.Messages)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult<ChatMessageRecord>.NotFound("Không tìm thấy hội thoại.");
        var sent = chat.Send(userId, command.Content, command.Attachments?.FirstOrDefault());
        if (!sent.IsSuccess)
            return sent.IsForbidden
                ? ServiceResult<ChatMessageRecord>.Forbidden(sent.Message)
                : sent.IsConflict
                    ? ServiceResult<ChatMessageRecord>.Conflict(sent.Message)
                    : ServiceResult<ChatMessageRecord>.Failure(sent.Message);

        var message = chat.Messages.Last();
        await db.SaveChangesAsync(ct);
        return ServiceResult<ChatMessageRecord>.Success(MapMessage(message), "Đã gửi tin nhắn.");
    }
}
