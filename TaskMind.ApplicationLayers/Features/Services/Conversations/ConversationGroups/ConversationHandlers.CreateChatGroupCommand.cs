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
    public async Task<ServiceResult<ChatGroupRecord>> Handle(CreateChatGroupCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ChatGroupRecord>.Unauthorized();
        var ids = (command.ParticipantIds ?? Array.Empty<Guid>()).Append(userId).Distinct().ToArray();
        var users = await db.Users.Where(user => ids.Contains(user.Id) &&
                                                  user.Status == EntityStatus.Active)
            .ToListAsync(ct);
        if (users.Count != ids.Length)
            return ServiceResult<ChatGroupRecord>.Failure("Một hoặc nhiều người tham gia không hoạt động hoặc không tồn tại.");

        var created = Chat.OpenGroup(users, command.Title);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ChatGroupRecord>.Failure(created.Message);
        db.Chats.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ChatGroupRecord>.Success(MapChat(created.Data), "Đã tạo hội thoại.");
    }
}
