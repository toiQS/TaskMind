using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Conversations;

public sealed record ChatGroupRecord(Guid Id, string Title, IReadOnlyList<Guid> MemberAccountIds);
public sealed record ChatMessageRecord(
    Guid Id, Guid SenderAccountId, string Content, DateTime SentAtUtc, string Status);
public sealed record ListChatGroupsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ChatGroupRecord>>>;
public sealed record CreateChatGroupCommand(string Title, IReadOnlyList<Guid> ParticipantIds)
    : IRequest<ServiceResult<ChatGroupRecord>>;
public sealed record GetChatGroupQuery(Guid ChatId) : IRequest<ServiceResult<ChatGroupRecord>>;
public sealed record ListChatMessagesQuery(Guid ChatId, string? Cursor, int Take)
    : IRequest<ServiceResult<PageResult<ChatMessageRecord>>>;
public sealed record SendChatMessageCommand(Guid ChatId, string Content, IReadOnlyList<string>? Attachments)
    : IRequest<ServiceResult<ChatMessageRecord>>;
public sealed record AddChatMembersCommand(Guid ChatId, IReadOnlyList<Guid> MemberIds)
    : IRequest<ServiceResult>;
public sealed record WithdrawChatMessageCommand(Guid ChatId, Guid MessageId)
    : IRequest<ServiceResult>;
public sealed record AdminChatAccessCommand(Guid ChatId, string Reason, string? Note, int MessageLimit)
    : IRequest<ServiceResult>;
public sealed record WithdrawAllChatMessagesCommand(Guid ChatId, string Reason)
    : IRequest<ServiceResult>;

public sealed class ConversationHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListChatGroupsQuery, ServiceResult<PageResult<ChatGroupRecord>>>,
    IRequestHandler<CreateChatGroupCommand, ServiceResult<ChatGroupRecord>>,
    IRequestHandler<GetChatGroupQuery, ServiceResult<ChatGroupRecord>>,
    IRequestHandler<ListChatMessagesQuery, ServiceResult<PageResult<ChatMessageRecord>>>,
    IRequestHandler<SendChatMessageCommand, ServiceResult<ChatMessageRecord>>,
    IRequestHandler<AddChatMembersCommand, ServiceResult>,
    IRequestHandler<WithdrawChatMessageCommand, ServiceResult>,
    IRequestHandler<AdminChatAccessCommand, ServiceResult>,
    IRequestHandler<WithdrawAllChatMessagesCommand, ServiceResult>
{
    public async Task<ServiceResult<PageResult<ChatGroupRecord>>> Handle(
        ListChatGroupsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ChatGroupRecord>>.Unauthorized();
        var source = db.Chats.AsNoTracking()
            .Where(chat => chat.Members.Any(member =>
                member.AccountId == userId && member.LeftAtUtc == null));
        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var chats = await source.Include(chat => chat.Members)
            .OrderByDescending(chat => chat.UpdateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<ChatGroupRecord>>.Success(new(
            chats.Select(MapChat).ToArray(), page, size, total));
    }

    public async Task<ServiceResult<ChatGroupRecord>> Handle(CreateChatGroupCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ChatGroupRecord>.Unauthorized();
        var ids = (command.ParticipantIds ?? Array.Empty<Guid>()).Append(userId).Distinct().ToArray();
        var users = await db.Users.Where(user => ids.Contains(user.Id) &&
                                                  user.Status == EntityStatus.Active)
            .ToListAsync(ct);
        if (users.Count != ids.Length)
            return ServiceResult<ChatGroupRecord>.Failure("Một hoặc nhiều người tham gia không hoạt động hoặc không tồn tại.");

        var created = Chat.OpenGroup(users, command.Title);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ChatGroupRecord>.Failure(created.Message);
        db.Chats.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ChatGroupRecord>.Success(MapChat(created.Data), "Đã tạo hội thoại.");
    }

    public async Task<ServiceResult<ChatGroupRecord>> Handle(GetChatGroupQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ChatGroupRecord>.Unauthorized();
        var chat = await db.Chats.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == query.ChatId, ct);
        if (chat is null) return ServiceResult<ChatGroupRecord>.NotFound("Không tìm thấy hội thoại.");
        if (!chat.MemberIds.Contains(userId))
            return ServiceResult<ChatGroupRecord>.Forbidden("Bạn không thuộc hội thoại này.");
        return ServiceResult<ChatGroupRecord>.Success(MapChat(chat));
    }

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

    public async Task<ServiceResult<ChatMessageRecord>> Handle(
        SendChatMessageCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ChatMessageRecord>.Unauthorized();
        if (command.Attachments is { Count: > 1 })
            return ServiceResult<ChatMessageRecord>.Failure("Mỗi tin nhắn chỉ hỗ trợ một tệp đính kèm.");
        var chat = await db.Chats.Include(item => item.Members).Include(item => item.Messages)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult<ChatMessageRecord>.NotFound("Không tìm thấy hội thoại.");
        var sent = chat.Send(userId, command.Content, command.Attachments?.FirstOrDefault());
        if (!sent.IsSuccess)
            return sent.IsForbidden
                ? ServiceResult<ChatMessageRecord>.Forbidden(sent.Message)
                : sent.IsConflict
                    ? ServiceResult<ChatMessageRecord>.Conflict(sent.Message)
                    : ServiceResult<ChatMessageRecord>.Failure(sent.Message);

        var message = chat.Messages.Last();
        await db.SaveChangesAsync(ct);
        return ServiceResult<ChatMessageRecord>.Success(MapMessage(message), "Đã gửi tin nhắn.");
    }

    public async Task<ServiceResult> Handle(AddChatMembersCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var ids = command.MemberIds?.Distinct().ToArray() ?? Array.Empty<Guid>();
        var activeCount = await db.Users.CountAsync(user =>
            ids.Contains(user.Id) && user.Status == EntityStatus.Active, ct);
        if (activeCount != ids.Length) return ServiceResult.Failure("Một hoặc nhiều thành viên không hoạt động.");
        var chat = await db.Chats.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy hội thoại.");
        var result = chat.AddMembers(userId, ids);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(WithdrawChatMessageCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var chat = await db.Chats.Include(item => item.Members).Include(item => item.Messages)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy hội thoại.");
        if (!chat.MemberIds.Contains(userId))
            return ServiceResult.Forbidden("Bạn không thuộc hội thoại này.");
        var message = chat.Messages.SingleOrDefault(item => item.Id == command.MessageId);
        if (message is null) return ServiceResult.NotFound("Không tìm thấy tin nhắn.");
        var result = message.Withdraw(userId);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(AdminChatAccessCommand command, CancellationToken ct)
    {
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult.Forbidden("Chỉ quản trị viên được yêu cầu quyền truy cập hội thoại.");
        if (session.GetUserId() is not { } adminId) return ServiceResult.Unauthorized();
        if (!await db.Chats.AnyAsync(item => item.Id == command.ChatId, ct))
            return ServiceResult.NotFound("Không tìm thấy hội thoại.");

        var request = AdminChatAccessRequest.Create(
            command.ChatId, adminId, command.Reason, command.MessageLimit);
        if (!request.IsSuccess || request.Data is null)
            return ServiceResult.Failure(request.Message);
        db.AdminChatAccessRequests.Add(request.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã ghi nhận yêu cầu truy cập hội thoại.");
    }

    public async Task<ServiceResult> Handle(WithdrawAllChatMessagesCommand command, CancellationToken ct)
    {
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult.Forbidden("Chỉ quản trị viên được kiểm duyệt hội thoại.");
        var chat = await db.Chats.Include(item => item.Messages)
            .SingleOrDefaultAsync(item => item.Id == command.ChatId, ct);
        if (chat is null) return ServiceResult.NotFound("Không tìm thấy hội thoại.");
        var result = chat.WithdrawAllMessages(command.Reason);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    private static ChatGroupRecord MapChat(Chat chat) =>
        new(chat.Id, chat.Name, chat.MemberIds.ToArray());

    private static ChatMessageRecord MapMessage(Message message) =>
        new(message.Id, message.SenderId, message.Content, message.CreateAt,
            message.IsWithdrawn ? "Withdrawn" : "Sent");
}
