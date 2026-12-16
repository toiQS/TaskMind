using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles paged listing of chat groups.</summary>
public sealed class ListChatGroupsHandler : IRequestHandler<ListChatGroupsQuery, ServiceResult<ChatGroupPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListChatGroupsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Returns the requested page of groups available to the active account.</summary>
    public async Task<ServiceResult<ChatGroupPageDto>> Handle(ListChatGroupsQuery query, CancellationToken ct)
    {
        if (!ChatRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<ChatGroupPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        var account = await ChatRules.GetActiveAccount(_db, _session, ct);
        if (account is null) return ServiceResult<ChatGroupPageDto>.Forbidden();
        var chats = _db.Chats.AsNoTracking()
            .Include(chat => chat.Members)
            .Where(chat =>
                chat.Status == EntityStatus.Active &&
                chat.Members.Any(member => member.AccountId == account.Id));
        var candidates = await chats.OrderByDescending(chat => chat.CreateAt).ThenBy(chat => chat.Id)
            .ToListAsync(ct);
        var rows = new List<Chat>();
        foreach (var candidate in candidates)
        {
            if (await ChatRules.AreCompatibleMembers(_db, candidate.MemberIds, ct))
                rows.Add(candidate);
        }
        var count = rows.Count;
        rows = rows.Skip(skip).Take(query.PageSize).ToList();
        var items = rows.Select(chat =>
            new ChatGroupDto(chat.Id, chat.MemberIds.ToArray(), chat.CreateAt)).ToArray();
        return ServiceResult<ChatGroupPageDto>.Success(
            new ChatGroupPageDto(items, query.Page, query.PageSize, count));
    }
}
