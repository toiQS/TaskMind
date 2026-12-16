using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles withdrawal of individual chat messages.</summary>
public sealed class WithdrawChatMessageHandler : IRequestHandler<WithdrawChatMessageCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public WithdrawChatMessageHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Checks withdrawal permissions and marks the requested message as withdrawn.</summary>
    public async Task<ServiceResult> Handle(WithdrawChatMessageCommand command, CancellationToken ct)
    {
        var account = await ChatRules.GetActiveAccount(_db, _session, ct);
        if (account is null) return ServiceResult.Forbidden();
        var chat = await _db.Chats
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item =>
            item.Id == command.GroupId &&
            item.Status == EntityStatus.Active &&
            item.Members.Any(member => member.AccountId == account.Id), ct);
        if (chat is null || !await ChatRules.AreCompatibleMembers(_db, chat.MemberIds, ct))
            return ServiceResult.NotFound("Không tìm thấy nhóm trò chuyện.");
        var message = await _db.Messages.SingleOrDefaultAsync(item =>
            item.Id == command.MessageId &&
            item.ChatId == chat.Id &&
            item.SenderAccountId == account.Id, ct);
        if (message is null) return ServiceResult.NotFound("Không tìm thấy tin nhắn của bạn.");
        var recalled = message.Recall();
        if (!recalled.IsSuccess) return ServiceResult.Failure(recalled.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã thu hồi tin nhắn.");
    }
}
