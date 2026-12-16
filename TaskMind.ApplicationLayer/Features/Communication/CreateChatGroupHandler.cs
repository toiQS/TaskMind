using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Communication;

/// <summary>Handles creation of member chat groups.</summary>
public sealed class CreateChatGroupHandler : IRequestHandler<CreateChatGroupCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CreateChatGroupHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Validates group membership and creates the group for the active account.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateChatGroupCommand command, CancellationToken ct)
    {
        var account = await ChatRules.GetActiveAccount(_db, _session, ct);
        if (account is null) return ServiceResult<Guid>.Forbidden();
        var memberIds = (command.MemberAccountIds ?? Array.Empty<Guid>())
            .Append(account.Id).Distinct().ToArray();
        if (!await ChatRules.AreActiveAccounts(_db, memberIds, ct))
            return ServiceResult<Guid>.Failure("Một hoặc nhiều thành viên không tồn tại hoặc không hoạt động.");
        if (!await ChatRules.AreCompatibleMembers(_db, memberIds, ct))
            return ServiceResult<Guid>.Failure(
                "Thành viên phải thuộc cùng phạm vi trò chuyện; Admin hệ thống không thể tham gia nhóm.");
        var created = Chat.Create(memberIds);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        _db.Chats.Add(created.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã tạo nhóm trò chuyện.");
    }
}
