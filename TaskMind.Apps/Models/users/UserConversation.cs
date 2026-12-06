using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed class UserConversation
{
    public UserConversation(
        string title,
        string context,
        IEnumerable<UserConversationMember> members,
        IEnumerable<UserConversationMessage> messages)
    {
        Title = title;
        Context = context;
        Members = new(members);
        Messages = new(messages);
    }

    public string Title { get; }
    public string Context { get; }
    public ObservableCollection<UserConversationMember> Members { get; }
    public ObservableCollection<UserConversationMessage> Messages { get; }
}
