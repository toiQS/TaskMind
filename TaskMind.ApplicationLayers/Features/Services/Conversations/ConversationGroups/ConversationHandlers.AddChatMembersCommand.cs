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
    public async Task<ServiceResult> Handle(AddChatMembersCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var ids = command.MemberIds?.Distinct().ToArray() ?? Array.Empty<Guid>();
        var activeCount = await db.Users.CountAsync(user =>
            ids.Contains(user.Id) && user.Status == EntityStatus.Active, ct);
        if (activeCount != ids.Length) return ServiceResult.Failure("Một hoặc nhiều thành viên không hoạt động.");
        var chat = await db.Chats.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy hội thoại.");
        var result = chat.AddMembers(userId, ids);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }
}
