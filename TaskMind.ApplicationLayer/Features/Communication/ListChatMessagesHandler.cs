using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles retrieval of paged chat history.</summary>
public sealed class ListChatMessagesHandler : IRequestHandler<ListChatMessagesQuery, ServiceResult<ChatMessagesPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListChatMessagesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Checks group access and returns messages before the requested timestamp.</summary>
    public async Task<ServiceResult<ChatMessagesPageDto>> Handle(ListChatMessagesQuery query, CancellationToken ct)
    {
        if (query.PageSize is < 1 or > 100)
            return ServiceResult<ChatMessagesPageDto>.Failure("PageSize phải từ 1 đến 100.");
        var account = await ChatRules.GetActiveAccount(_db, _session, ct);
        if (account is null) return ServiceResult<ChatMessagesPageDto>.Forbidden();
        var chat = await _db.Chats.AsNoTracking()
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item =>
            item.Id == query.GroupId &&
            item.Status == EntityStatus.Active &&
            item.Members.Any(member => member.AccountId == account.Id), ct);
        if (chat is null || !await ChatRules.AreCompatibleMembers(_db, chat.MemberIds, ct))
            return ServiceResult<ChatMessagesPageDto>.NotFound("Không tìm thấy nhóm trò chuyện.");
        var messages = _db.Messages.AsNoTracking().Where(message => message.ChatId == chat.Id);
        if (query.Before.HasValue)
            messages = messages.Where(message => message.SentAtUtc < query.Before.Value.UtcDateTime);
        var items = await messages.OrderByDescending(message => message.SentAtUtc).ThenByDescending(message => message.Id)
            .Take(query.PageSize)
            .Select(message => new ChatMessageDto(
                message.Id,
                message.SenderAccountId,
                message.Status == EntityStatus.Deleted ? null : message.Content,
                message.Status == EntityStatus.Deleted ? "Withdrawn" : "Sent",
                message.SentAtUtc))
            .ToListAsync(ct);
        return ServiceResult<ChatMessagesPageDto>.Success(new ChatMessagesPageDto(items, query.PageSize));
    }
}
