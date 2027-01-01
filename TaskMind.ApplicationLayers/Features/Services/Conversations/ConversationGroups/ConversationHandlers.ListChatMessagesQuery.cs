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
    public async Task<ServiceResult<PageResult<ChatMessageRecord>>> Handle(
        ListChatMessagesQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ChatMessageRecord>>.Unauthorized();
        var chat = await db.Chats.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == query.ChatId, ct);
        if (chat is null) return ServiceResult<PageResult<ChatMessageRecord>>.NotFound("Không tìm thấy hội thoại.");
        if (!chat.MemberIds.Contains(userId))
            return ServiceResult<PageResult<ChatMessageRecord>>.Forbidden("Bạn không thuộc hội thoại này.");

        var source = db.Messages.AsNoTracking().Where(item => item.ChatId == query.ChatId);
        if (!string.IsNullOrWhiteSpace(query.Cursor))
        {
            if (!Guid.TryParse(query.Cursor, out var cursorId))
                return ServiceResult<PageResult<ChatMessageRecord>>.Failure("Con trỏ tin nhắn không hợp lệ.");
            var cursor = await source.Where(item => item.Id == cursorId)
                .Select(item => new { item.Id, item.CreateAt }).SingleOrDefaultAsync(ct);
            if (cursor is null) return ServiceResult<PageResult<ChatMessageRecord>>.NotFound("Không tìm thấy con trỏ tin nhắn.");
            source = source.Where(item => item.CreateAt > cursor.CreateAt);
        }

        var pageSize = Math.Clamp(query.Take, 1, 100);
        var total = await source.CountAsync(ct);
        var messages = await source.OrderBy(item => item.CreateAt).ThenBy(item => item.Id)
            .Take(pageSize).Select(item => new ChatMessageRecord(
                item.Id, item.SenderId, item.Content, item.CreateAt,
                item.IsWithdrawn ? "Withdrawn" : "Sent"))
            .ToListAsync(ct);
        return ServiceResult<PageResult<ChatMessageRecord>>.Success(
            new(messages, 1, pageSize, total));
    }
}
