using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles sending messages to chat groups.</summary>
public sealed class SendChatMessageHandler : IRequestHandler<SendChatMessageCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public SendChatMessageHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Checks group membership and persists the new message.</summary>
    public async Task<ServiceResult<Guid>> Handle(SendChatMessageCommand command, CancellationToken ct)
    {
        var account = await ChatRules.GetActiveAccount(_db, _session, ct);
        if (account is null) return ServiceResult<Guid>.Forbidden();
        var chat = await _db.Chats
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item =>
            item.Id == command.GroupId &&
            item.Status == EntityStatus.Active &&
            item.Members.Any(member => member.AccountId == account.Id), ct);
        if (chat is null || !await ChatRules.AreCompatibleMembers(_db, chat.MemberIds, ct))
            return ServiceResult<Guid>.NotFound("Không tìm thấy nhóm trò chuyện.");
        var sent = chat.SendMessage(account.Id, command.Content);
        if (!sent.IsSuccess || sent.Data is null)
            return ServiceResult<Guid>.Failure(sent.Message);
        foreach (var recipientId in chat.MemberIds.Where(id => id != account.Id))
        {
            var notification = Notification.Create(
                recipientId,
                "Tin nhắn mới",
                $"Bạn có tin nhắn mới trong nhóm trò chuyện {chat.Id}.",
                NotificationType.System);
            if (!notification.IsSuccess || notification.Data is null)
                return ServiceResult<Guid>.Error(notification.Message);
            _db.Notifications.Add(notification.Data);
        }
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(sent.Data.Id, "Đã gửi tin nhắn.");
    }
}
