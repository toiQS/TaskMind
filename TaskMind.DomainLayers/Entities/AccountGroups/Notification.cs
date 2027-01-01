using TaskMind.DomainLayers.Commons;

namespace TaskMind.DomainLayers.Entities.AccountGroups;

/// <summary>Thông báo trong hộp thư của một tài khoản.</summary>
public class Notification : EntityBase
{
    public Guid RecipientAccountId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string? Link { get; private set; }
    public bool IsRead { get; private set; }

    private Notification() { }

    public static ServiceResult<Notification> Create(Guid recipientAccountId, string title, string message,
        string? link = null) =>
        recipientAccountId == Guid.Empty || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(message)
            ? ServiceResult<Notification>.Failure("Thông báo không hợp lệ.")
            : ServiceResult<Notification>.Success(new Notification
            {
                RecipientAccountId = recipientAccountId,
                Title = title.Trim(),
                Message = message.Trim(),
                Link = link
            });

    public void MarkRead()
    {
        if (IsRead) return;
        IsRead = true;
        MarkUpdated();
    }
}
