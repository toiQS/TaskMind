namespace TaskMind.ApplicationLayer.Models.Conversations;

/// <summary>
///     A message sent in a conversation.
/// <para>VI: Tin nhắn được gửi trong cuộc hội thoại.</para>
/// </summary>
public sealed record MessageResult(Guid Id, Guid ConversationId, Guid SenderId, string Content, DateTimeOffset SentAt, bool IsWithdrawn);
