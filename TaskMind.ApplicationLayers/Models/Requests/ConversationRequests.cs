using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Create
/// <summary>
///     Fields used to create a conversation or discussion group.
/// <para>VI: Tạo cuộc hội thoại hoặc nhóm trao đổi.</para>
/// </summary>
public sealed record CreateConversationRequest(string Title, IReadOnlyList<Guid> ParticipantIds);
#endregion

#region Send
/// <summary>
///     Content and optional attachments for a new message.
/// <para>VI: Nội dung tin nhắn mới.</para>
/// </summary>
public sealed record SendMessageRequest(string Content, IReadOnlyList<string>? AttachmentReferences);
#endregion
