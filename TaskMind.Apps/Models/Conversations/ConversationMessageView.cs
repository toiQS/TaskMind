using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public sealed record ConversationMessageView(
    string Sender,
    string Content,
    string Time,
    bool IsOutgoing);

