using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public sealed class Conversation : ViewModelBase
{
    private string _name;
    private string _context;

    public Conversation(
        Guid id,
        string name,
        string context,
        IEnumerable<ConversationMessage> messages,
        IEnumerable<ConversationMember>? members = null,
        int unreadCount = 0,
        bool isDirectConversation = false,
        Guid? projectId = null,
        string? projectScope = null)
    {
        Id = id;
        _name = name;
        _context = context;
        Messages = new(messages);
        Members = new(members ?? Array.Empty<ConversationMember>());
        UnreadCount = unreadCount;
        IsDirectConversation = isDirectConversation;
        ProjectId = projectId;
        ProjectScope = projectScope;
        Messages.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(LastMessage));
            OnPropertyChanged(nameof(LastMessageTime));
        };
    }

    public Guid Id { get; }
    public string Name => _name;
    public string Context => _context;
    public ObservableCollection<ConversationMessage> Messages { get; }
    public ObservableCollection<ConversationMember> Members { get; }
    public int UnreadCount { get; }
    public bool IsDirectConversation { get; }
    public Guid? ProjectId { get; private set; }
    public string? ProjectScope { get; private set; }
    public string LastMessage => Messages.Count == 0 ? "Chưa có tin nhắn" : Messages[^1].Content;
    public string LastMessageTime => Messages.Count == 0 ? string.Empty : Messages[^1].Time;

    public void AddMessage(ConversationMessage message) => Messages.Add(message);

    public void SyncProjectChannel(
        string projectScope,
        Guid projectId,
        string name,
        string context,
        IEnumerable<ConversationMember> members)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectScope);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        ArgumentNullException.ThrowIfNull(members);

        var updatedMembers = members.DistinctBy(member => member.Id).ToArray();
        if (updatedMembers.Length == 0)
            throw new ArgumentException("Kênh dự án phải có ít nhất một thành viên.", nameof(members));

        SetProperty(ref _name, name, nameof(Name));
        SetProperty(ref _context, context, nameof(Context));
        if (ProjectId != projectId)
        {
            ProjectId = projectId;
            OnPropertyChanged(nameof(ProjectId));
        }
        if (!string.Equals(ProjectScope, projectScope, StringComparison.Ordinal))
        {
            ProjectScope = projectScope;
            OnPropertyChanged(nameof(ProjectScope));
        }

        foreach (var member in updatedMembers)
        {
            if (!Members.Any(existing => existing.Id == member.Id))
                Members.Add(member);
        }

        foreach (var existing in Members.ToArray())
        {
            var index = Members.IndexOf(existing);
            var updated = updatedMembers.FirstOrDefault(member => member.Id == existing.Id);
            if (updated is null)
                Members.RemoveAt(index);
            else if (updated != existing)
                Members[index] = updated;
        }
    }
}

