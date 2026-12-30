namespace TaskMind.ApplicationLayer.Models.Users;

/// <summary>
///     A notification delivered to the user's inbox.
/// <para>VI: Thông báo trong hộp thư của người dùng.</para>
/// </summary>
public sealed record NotificationResult(Guid Id, string Title, string Message, DateTimeOffset CreatedAt, bool IsRead, string? Link);
