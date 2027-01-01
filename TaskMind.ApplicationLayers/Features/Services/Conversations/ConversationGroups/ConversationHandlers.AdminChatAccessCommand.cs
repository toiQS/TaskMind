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
    public async Task<ServiceResult> Handle(AdminChatAccessCommand command, CancellationToken ct)
    {
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult.Forbidden("Chỉ quản trị viên được yêu cầu quyền truy cập hội thoại.");
        if (session.GetUserId() is not { } adminId) return ServiceResult.Unauthorized();
        if (!await db.Chats.AnyAsync(item => item.Id == command.ChatId, ct))
            return ServiceResult.NotFound("Không tìm thấy hội thoại.");

        var request = AdminChatAccessRequest.Create(
            command.ChatId, adminId, command.Reason, command.MessageLimit);
        if (!request.IsSuccess || request.Data is null)
            return ServiceResult.Failure(request.Message);
        db.AdminChatAccessRequests.Add(request.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã ghi nhận yêu cầu truy cập hội thoại.");
    }
}
