using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles deletion of chat groups.</summary>
public sealed class DeleteChatGroupHandler : IRequestHandler<DeleteChatGroupCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public DeleteChatGroupHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Checks the caller's authority and removes the requested group.</summary>
    public async Task<ServiceResult> Handle(DeleteChatGroupCommand command, CancellationToken ct)
    {
        var admin = await ChatRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult.Forbidden();
        var reason = command.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return ServiceResult.Failure("Lý do xóa hội thoại là bắt buộc và không được vượt quá 500 ký tự.");
        var chat = await _db.Chats.SingleOrDefaultAsync(item =>
            item.Id == command.GroupId && item.Status == EntityStatus.Active, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy nhóm trò chuyện.");
        chat.UpdateStatus(EntityStatus.Deleted);
        var safeReason = new string(reason.Where(character => !char.IsControl(character)).ToArray());
        var audit = AuditLog.Record(admin.Id, $"ChatGroupDeleted: {safeReason}", "Chat", chat.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã xoá nhóm trò chuyện.");
    }
}
