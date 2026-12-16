namespace TaskMind.ApplicationLayer.Models.Conversations;

/// <summary>
///     Fields used to create a conversation or discussion group.
/// <para>VI: Tạo cuộc hội thoại hoặc nhóm trao đổi.</para>
/// </summary>
public sealed record CreateConversationRequest(string Title, IReadOnlyList<Guid> ParticipantIds);
