using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles audited administrator access to chat history.</summary>
public sealed class AdminChatAccessHandler
    : IRequestHandler<AdminChatAccessCommand, ServiceResult<AdminChatAccessDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public AdminChatAccessHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Authorizes and records the access reason before returning the requested history.</summary>
    public async Task<ServiceResult<AdminChatAccessDto>> Handle(
        AdminChatAccessCommand command, CancellationToken ct)
    {
        var admin = await ChatRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult<AdminChatAccessDto>.Forbidden();
        var reason = command.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return ServiceResult<AdminChatAccessDto>.Failure(
                "Lý do truy cập là bắt buộc và không được vượt quá 500 ký tự.");
        if (command.PageSize is < 1 or > 100)
            return ServiceResult<AdminChatAccessDto>.Failure("PageSize phải từ 1 đến 100.");

        var chat = await _db.Chats.AsNoTracking()
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item =>
            item.Id == command.GroupId && item.Status == EntityStatus.Active, ct);
        if (chat is null)
            return ServiceResult<AdminChatAccessDto>.NotFound("Không tìm thấy nhóm trò chuyện.");
        var messages = _db.Messages.AsNoTracking().Where(item => item.ChatId == chat.Id);
        if (command.Before.HasValue)
            messages = messages.Where(item =>
                item.SentAtUtc < command.Before.Value.UtcDateTime);
        var rows = await messages.OrderByDescending(item => item.SentAtUtc)
            .ThenByDescending(item => item.Id)
            .Take(command.PageSize)
            .Select(item => new ChatMessageDto(
                item.Id,
                item.SenderAccountId,
                item.Status == EntityStatus.Deleted ? null : item.Content,
                item.Status == EntityStatus.Deleted ? "Withdrawn" : "Sent",
                item.SentAtUtc))
            .ToArrayAsync(ct);

        var safeReason = new string(reason.Where(character => !char.IsControl(character)).ToArray());
        var audit = AuditLog.Record(
            admin.Id, $"AdminChatAccess: {safeReason}", "Chat", chat.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<AdminChatAccessDto>.Error(audit.Message);
        var response = new AdminChatAccessDto(
            new ChatGroupDto(chat.Id, chat.MemberIds.ToArray(), chat.CreateAt),
            new ChatMessagesPageDto(rows, command.PageSize));
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);

        return ServiceResult<AdminChatAccessDto>.Success(response);
    }
}
