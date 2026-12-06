using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed class TeacherConversation : INotifyPropertyChanged
{
    private readonly Conversation _source;
    private readonly string _teacherId;
    private readonly string _teacherName;

    public TeacherConversation(Conversation source, string teacherId, string teacherName)
    {
        _source = source;
        _teacherId = teacherId;
        _teacherName = teacherName;
        Members = [];
        Messages = new ConversationMessageViewCollection(teacherId);
        Messages.SetSource(source);
        _source.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Conversation.LastMessage))
                PropertyChanged?.Invoke(this, new(nameof(LastMessage)));
            else if (e.PropertyName == nameof(Conversation.LastMessageTime))
                PropertyChanged?.Invoke(this, new(nameof(LastMessageTime)));
        };
        _source.Members.CollectionChanged += (_, _) => RefreshMembers();
        RefreshMembers();
    }

    public string Name => _source.Name;
    public string Context => _source.Context;
    public string LastMessage => _source.LastMessage;
    public string LastMessageTime => _source.LastMessageTime;
    public int UnreadCount => 0;
    public ObservableCollection<ConversationMember> Members { get; }
    public ConversationMessageViewCollection Messages { get; }

    public void SendMessage(string content, string time) =>
        _source.AddMessage(new ConversationMessage(_teacherId, _teacherName, content, time));

    private void RefreshMembers()
    {
        Members.Clear();
        foreach (var member in _source.Members)
            Members.Add(member);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

