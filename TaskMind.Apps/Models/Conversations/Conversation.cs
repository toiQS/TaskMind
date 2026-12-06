using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public sealed class Conversation : ViewModelBase
{
    public Conversation(
        string id,
        string name,
        string context,
        IEnumerable<ConversationMessage> messages,
        IEnumerable<ConversationMember>? members = null,
        int unreadCount = 0,
        bool isDirectConversation = false)
    {
        Id = id;
        Name = name;
        Context = context;
        Messages = new(messages);
        Members = new(members ?? Array.Empty<ConversationMember>());
        UnreadCount = unreadCount;
        IsDirectConversation = isDirectConversation;
        Messages.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(LastMessage));
            OnPropertyChanged(nameof(LastMessageTime));
        };
    }

    public string Id { get; }
    public string Name { get; }
    public string Context { get; }
    public ObservableCollection<ConversationMessage> Messages { get; }
    public ObservableCollection<ConversationMember> Members { get; }
    public int UnreadCount { get; }
    public bool IsDirectConversation { get; }
    public string LastMessage => Messages.Count == 0 ? "Chưa có tin nhắn" : Messages[^1].Content;
    public string LastMessageTime => Messages.Count == 0 ? string.Empty : Messages[^1].Time;

    public void AddMessage(ConversationMessage message) => Messages.Add(message);
}

