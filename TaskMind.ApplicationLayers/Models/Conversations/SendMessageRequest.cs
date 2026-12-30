namespace TaskMind.ApplicationLayer.Models.Conversations;

/// <summary>
///     Content and optional attachments for a new message.
/// <para>VI: Nội dung tin nhắn mới.</para>
/// </summary>
public sealed record SendMessageRequest(string Content, IReadOnlyList<string>? AttachmentReferences);
