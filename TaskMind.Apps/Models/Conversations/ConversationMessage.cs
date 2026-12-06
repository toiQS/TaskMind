using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public sealed record ConversationMessage(
    string SenderId,
    string Sender,
    string Content,
    string Time);

