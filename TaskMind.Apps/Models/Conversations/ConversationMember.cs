using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public sealed record ConversationMember(
    string Id,
    string Name,
    string Role,
    string Type = "",
    string? InterviewStatus = null,
    string? Detail = null);

