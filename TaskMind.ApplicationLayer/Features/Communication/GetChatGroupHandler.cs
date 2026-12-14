using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles retrieval of individual chat groups.</summary>
public sealed class GetChatGroupHandler : IRequestHandler<GetChatGroupQuery, ServiceResult<ChatGroupDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public GetChatGroupHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Returns the requested group when it is visible to the caller.</summary>
    public async Task<ServiceResult<ChatGroupDto>> Handle(GetChatGroupQuery query, CancellationToken ct)
    {
        var account = await ChatRules.GetActiveAccount(_db, _session, ct);
        if (account is null) return ServiceResult<ChatGroupDto>.Forbidden();
        var chat = await _db.Chats.AsNoTracking()
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item =>
            item.Id == query.GroupId &&
            item.Status == EntityStatus.Active &&
            item.Members.Any(member => member.AccountId == account.Id), ct);
        if (chat is null || !await ChatRules.AreCompatibleMembers(_db, chat.MemberIds, ct))
            return ServiceResult<ChatGroupDto>.NotFound("Không tìm thấy nhóm trò chuyện.");
        return ServiceResult<ChatGroupDto>.Success(
            new ChatGroupDto(chat.Id, chat.MemberIds.ToArray(), chat.CreateAt));
    }
}
