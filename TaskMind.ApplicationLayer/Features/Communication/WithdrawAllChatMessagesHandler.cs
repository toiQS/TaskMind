using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles group-wide withdrawal of chat messages.</summary>
public sealed class WithdrawAllChatMessagesHandler
    : IRequestHandler<WithdrawAllChatMessagesCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public WithdrawAllChatMessagesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Allows a system administrator to withdraw all group messages and record the action.</summary>
    public async Task<ServiceResult> Handle(WithdrawAllChatMessagesCommand command, CancellationToken ct)
    {
        var admin = await ChatRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult.Forbidden();
        var chat = await _db.Chats.SingleOrDefaultAsync(item => item.Id == command.GroupId, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy nhóm trò chuyện.");
        var activeMessages = await _db.Messages
            .Where(message => message.ChatId == chat.Id && message.Status != EntityStatus.Deleted)
            .ToListAsync(ct);
        foreach (var message in activeMessages)
        {
            var result = message.Recall();
            if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        }
        var audit = AuditLog.Record(admin.Id, "ChatMessagesWithdrawn", "Chat", chat.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success($"Đã thu hồi {activeMessages.Count} tin nhắn.");
    }
}
