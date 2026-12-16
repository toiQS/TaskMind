using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles membership changes for chat groups.</summary>
public sealed class AddChatMembersHandler : IRequestHandler<AddChatMembersCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public AddChatMembersHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Authorizes the caller and adds valid accounts to the requested group.</summary>
    public async Task<ServiceResult> Handle(AddChatMembersCommand command, CancellationToken ct)
    {
        var account = await ChatRules.GetActiveAccount(_db, _session, ct);
        if (account is null) return ServiceResult.Forbidden();
        var chat = await _db.Chats
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item =>
            item.Id == command.GroupId &&
            item.Status == EntityStatus.Active &&
            item.Members.Any(member => member.AccountId == account.Id), ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy nhóm trò chuyện.");
        var memberIds = (command.MemberAccountIds ?? Array.Empty<Guid>()).Distinct().ToArray();
        if (memberIds.Length == 0) return ServiceResult.Failure("Cần chỉ định ít nhất một thành viên.");
        if (!await ChatRules.AreActiveAccounts(_db, memberIds, ct))
            return ServiceResult.Failure("Một hoặc nhiều thành viên không tồn tại hoặc không hoạt động.");
        if (!await ChatRules.AreCompatibleMembers(_db, chat.MemberIds.Concat(memberIds).Distinct().ToArray(), ct))
            return ServiceResult.Failure(
                "Thành viên phải thuộc cùng phạm vi trò chuyện; Admin hệ thống không thể tham gia nhóm.");
        foreach (var memberId in memberIds)
        {
            var added = chat.AddMember(memberId);
            if (!added.IsSuccess) return ServiceResult.Failure(added.Message);
        }
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã thêm thành viên vào nhóm trò chuyện.");
    }
}
