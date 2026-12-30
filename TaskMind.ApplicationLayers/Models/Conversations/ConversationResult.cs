namespace TaskMind.ApplicationLayer.Models.Conversations;

/// <summary>
///     A conversation and its participants.
/// <para>VI: Cuộc hội thoại và người tham gia.</para>
/// </summary>
public sealed record ConversationResult(Guid Id, string Title, IReadOnlyList<ConversationParticipantResult> Participants, DateTimeOffset? LastMessageAt);
