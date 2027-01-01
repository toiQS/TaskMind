using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Conversations;

public sealed partial class ConversationHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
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


















    private static ChatGroupRecord MapChat(Chat chat) =>
        new(chat.Id, chat.Name, chat.MemberIds.ToArray());

    private static ChatMessageRecord MapMessage(Message message) =>
        new(message.Id, message.SenderId, message.Content, message.CreateAt,
            message.IsWithdrawn ? "Withdrawn" : "Sent");
}
