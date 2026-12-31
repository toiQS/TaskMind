using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Conversation
/// <summary>
///     A user participating in a conversation.
/// <para>VI: Người dùng tham gia cuộc hội thoại.</para>
/// </summary>
public sealed record ConversationParticipantResult(Guid UserId, string DisplayName, string Role);

/// <summary>
///     A conversation and its participants.
/// <para>VI: Cuộc hội thoại và người tham gia.</para>
/// </summary>
public sealed record ConversationResult(Guid Id, string Title, IReadOnlyList<ConversationParticipantResult> Participants, DateTimeOffset? LastMessageAt);
#endregion

#region Message
/// <summary>
///     A message sent in a conversation.
/// <para>VI: Tin nhắn được gửi trong cuộc hội thoại.</para>
/// </summary>
public sealed record MessageResult(Guid Id, Guid ConversationId, Guid SenderId, string Content, DateTimeOffset SentAt, bool IsWithdrawn);
#endregion
