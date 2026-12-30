namespace TaskMind.ApplicationLayer.Models.Conversations;

/// <summary>
///     A user participating in a conversation.
/// <para>VI: Người dùng tham gia cuộc hội thoại.</para>
/// </summary>
public sealed record ConversationParticipantResult(Guid UserId, string DisplayName, string Role);
