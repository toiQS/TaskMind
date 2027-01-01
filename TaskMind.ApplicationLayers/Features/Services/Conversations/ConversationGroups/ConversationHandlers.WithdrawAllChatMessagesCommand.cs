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
    public async Task<ServiceResult> Handle(WithdrawAllChatMessagesCommand command, CancellationToken ct)
    {
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult.Forbidden("Chỉ quản trị viên được kiểm duyệt hội thoại.");
        var chat = await db.Chats.Include(item => item.Messages)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy hội thoại.");
        var result = chat.WithdrawAllMessages(command.Reason);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }
}
