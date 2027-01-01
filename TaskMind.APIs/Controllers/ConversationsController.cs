using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Provides private conversations, group membership, messaging and moderation operations.
/// <para>VI: Cung cấp API hội thoại riêng tư, thành viên nhóm, nhắn tin và kiểm duyệt.</para>
/// </summary>
public sealed class ConversationsController : ApiScaffoldControllerBase
{
    public ConversationsController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Lists conversations visible to the signed-in user.
    /// <para>VI: Liệt kê các hội thoại mà người dùng đang đăng nhập được phép xem.</para>
    /// </summary>
    [HttpGet("conversations")]
    [EndpointSummary("List my conversations / Liệt kê hội thoại của tôi")]
    public async Task<ActionResult<ApiResult<PageResult<ConversationResult>>>> ListConversations(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 30,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListChatGroupsQuery(page, pageSize),
            result => new PageResult<ConversationResult>(
                result.Items.Select(chat => new ConversationResult(chat.Id, "Hội thoại", chat.MemberAccountIds
                    .Select(id => new ConversationParticipantResult(id, id.ToString(), "Member")).ToArray(), null)).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Creates a conversation with the selected participants.
    /// <para>VI: Tạo hội thoại với những người tham gia được chọn.</para>
    /// </summary>
    [HttpPost("conversations")]
    [EndpointSummary("Create conversation / Tạo hội thoại")]
    public async Task<ActionResult<ApiResult<ConversationResult>>> CreateConversation(
        [FromBody] CreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateChatGroupCommand(request.Title, request.ParticipantIds), cancellationToken);
        var conversation = result.IsSuccess
            ? new ConversationResult(result.Data.Id, result.Data.Title,
                result.Data.MemberAccountIds.Select(id => new ConversationParticipantResult(id, id.ToString(), "Member")).ToArray(), null)
            : null;
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ConversationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message, conversation));
    }

    /// <summary>
    ///     Returns a conversation and its participant list after checking membership access.
    /// <para>VI: Kiểm tra quyền thành viên rồi trả về hội thoại cùng danh sách
    ///     người tham gia.</para>
    /// </summary>
    [HttpGet("conversations/{conversationId:guid}")]
    [EndpointSummary("Get conversation / Lấy hội thoại")]
    public async Task<ActionResult<ApiResult<ConversationResult>>> GetConversation(
        Guid conversationId,
        CancellationToken cancellationToken) =>
        await Execute(
            new GetChatGroupQuery(conversationId),
            chat => new ConversationResult(chat.Id, "Hội thoại", chat.MemberAccountIds
                .Select(id => new ConversationParticipantResult(id, id.ToString(), "Member")).ToArray(), null),
            cancellationToken);

    /// <summary>
    ///     Lists messages in chronological order with cursor-based pagination.
    /// <para>VI: Liệt kê tin nhắn theo thứ tự thời gian với phân trang bằng con trỏ.</para>
    /// </summary>
    [HttpGet("conversations/{conversationId:guid}/messages")]
    [EndpointSummary("List conversation messages / Liệt kê tin nhắn hội thoại")]
    public async Task<ActionResult<ApiResult<PageResult<MessageResult>>>> ListMessages(
        Guid conversationId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListChatMessagesQuery(conversationId, null, pageSize),
            result => new PageResult<MessageResult>(
                result.Items.Select(message => new MessageResult(message.Id, conversationId, message.SenderAccountId,
                    message.Content ?? string.Empty,
                    new DateTimeOffset(DateTime.SpecifyKind(message.SentAtUtc, DateTimeKind.Utc)),
                    message.Status == "Withdrawn")).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Sends a message and optional attachment references to a conversation.
    /// <para>VI: Gửi tin nhắn cùng tham chiếu tệp đính kèm tùy chọn vào hội thoại.</para>
    /// </summary>
    [HttpPost("conversations/{conversationId:guid}/messages")]
    [EndpointSummary("Send conversation message / Gửi tin nhắn hội thoại")]
    public async Task<ActionResult<ApiResult<MessageResult>>> SendMessage(
        Guid conversationId, [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new SendChatMessageCommand(
            conversationId, request.Content, request.AttachmentReferences), cancellationToken);
        var message = result.IsSuccess
            ? new MessageResult(result.Data.Id, conversationId, result.Data.SenderAccountId,
                result.Data.Content,
                new DateTimeOffset(DateTime.SpecifyKind(result.Data.SentAtUtc, DateTimeKind.Utc)),
                result.Data.Status == "Withdrawn")
            : null;
        return StatusCode(GetStatusCode(result.Status), new ApiResult<MessageResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message, message));
    }

    /// <summary>
    ///     Adds participants to a conversation and returns its updated membership.
    /// <para>VI: Thêm người tham gia vào hội thoại và trả về danh sách thành
    ///     viên đã cập nhật.</para>
    /// </summary>
    [HttpPost("conversations/{conversationId:guid}/participants")]
    [EndpointSummary("Add conversation participants / Thêm người tham gia hội thoại")]
    public async Task<ActionResult<ApiResult<ConversationResult>>> AddParticipants(
        Guid conversationId, [FromBody] CreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new AddChatMembersCommand(conversationId, request.ParticipantIds), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<ConversationResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
        return await GetConversation(conversationId, cancellationToken);
    }

    /// <summary>
    ///     Withdraws one of the current user's messages from the conversation.
    /// <para>VI: Thu hồi một tin nhắn của người dùng hiện tại trong hội thoại.</para>
    /// </summary>
    [HttpPost("conversations/{conversationId:guid}/messages/{messageId:guid}/withdrawal")]
    [EndpointSummary("Withdraw conversation message / Thu hồi tin nhắn hội thoại")]
    public async Task<ActionResult<ApiResult<OperationResult>>> WithdrawMessage(
        Guid conversationId, Guid messageId,
        CancellationToken cancellationToken) =>
        await Execute(
            new WithdrawChatMessageCommand(conversationId, messageId),
            (success, message) => new OperationResult(messageId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Lists audit events for protected conversation operations.
    /// <para>VI: Liệt kê sự kiện kiểm toán của các thao tác hội thoại được bảo vệ.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/conversation-audit-logs")]
    [EndpointSummary("List conversation audit logs / Liệt kê nhật ký hội thoại")]
    public async Task<ActionResult<ApiResult<PageResult<AuditLogResult>>>> ListConversationAuditLogs(
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListAuditLogsQuery(null, null, from, to, page, pageSize),
            result => new PageResult<AuditLogResult>(
                result.Items.Select(item => new AuditLogResult(
                    item.Id,
                    item.ActorAccountId.ToString(),
                    item.Action,
                    item.EntityType,
                    new DateTimeOffset(item.CreatedAtUtc))).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Records a privileged request to access a conversation for moderation.
    /// <para>VI: Ghi nhận yêu cầu có thẩm quyền truy cập hội thoại để kiểm duyệt.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/conversations/{conversationId:guid}/access-requests")]
    [EndpointSummary(
        "Request admin conversation access / " +
        "Yêu cầu quyền quản trị truy cập hội thoại")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RequestAdminAccess(
        Guid conversationId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new AdminChatAccessCommand(conversationId, request.Reason, null, 50),
            (success, message) => new OperationResult(
                conversationId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Withdraws all messages in a conversation when required by an administrator decision.
    /// <para>VI: Thu hồi toàn bộ tin nhắn trong hội thoại theo quyết định của quản trị viên.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/conversations/{conversationId:guid}/message-withdrawals")]
    [EndpointSummary("Withdraw all conversation messages / Thu hồi toàn bộ tin nhắn")]
    public async Task<ActionResult<ApiResult<OperationResult>>> WithdrawAllMessages(
        Guid conversationId, [FromBody] ModerationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new WithdrawAllChatMessagesCommand(conversationId, request.Reason),
            (success, message) => new OperationResult(conversationId, success ? "success" : "failed", message),
            cancellationToken);
}
