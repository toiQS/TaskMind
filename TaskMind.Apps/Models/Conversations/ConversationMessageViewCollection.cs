using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public sealed class ConversationMessageViewCollection : ObservableCollection<ConversationMessageView>
{
    private readonly string _currentUserId;
    private Conversation? _source;

    public ConversationMessageViewCollection(string currentUserId)
    {
        _currentUserId = currentUserId;
    }

    public void SetSource(Conversation? source)
    {
        if (ReferenceEquals(_source, source))
            return;

        if (_source is not null)
            _source.Messages.CollectionChanged -= OnMessagesChanged;
        _source = source;
        Clear();
        if (_source is null)
            return;

        _source.Messages.CollectionChanged += OnMessagesChanged;
        Refresh();
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

    private void Refresh()
    {
        Clear();
        if (_source is null)
            return;

        foreach (var message in _source.Messages)
        {
            var isOutgoing = message.SenderId == _currentUserId;
            Add(new ConversationMessageView(
                isOutgoing ? "Bạn" : message.Sender,
                message.Content,
                message.Time,
                isOutgoing));
        }
    }
}

