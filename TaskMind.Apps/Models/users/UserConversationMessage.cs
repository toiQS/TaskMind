using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed class UserConversationMessage
{
    public UserConversationMessage(string sender, string content, DateTime sentAt)
    {
        Sender = sender;
        Content = content;
        SentAt = sentAt;
    }

    public string Sender { get; }
    public string Content { get; }
    public DateTime SentAt { get; }
    public string TimeLabel => SentAt.ToString("HH:mm");
}

