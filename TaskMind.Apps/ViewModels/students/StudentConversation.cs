using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentConversation : ViewModelBase
{
    private string _title;
    private string _context;

    public StudentConversation(
        string title,
        string context,
        IEnumerable<string> members,
        IEnumerable<StudentConversationMessage> messages,
        Guid? projectId = null,
        Guid? conversationId = null)
    {
        _title = title;
        _context = context;
        Members = new(members);
        Messages = new(messages);
        ProjectId = projectId;
        ConversationId = conversationId;
        Messages.CollectionChanged += (_, _) => OnPropertyChanged(nameof(LastMessage));
    }

    public string Title => _title;
    public string Context => _context;
    public ObservableCollection<string> Members { get; }
    public ObservableCollection<StudentConversationMessage> Messages { get; }
    public Guid? ProjectId { get; private set; }
    public Guid? ConversationId { get; }
    public string LastMessage => Messages.Count == 0 ? "Chưa có tin nhắn" : Messages[^1].Content;
    public void AddMessage(string content) => Messages.Add(new("Bạn", content, DateTime.Now));

    public void SyncProject(Guid projectId, string title, IEnumerable<string> members)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(members);

        var updatedMembers = members.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (updatedMembers.Length == 0)
            throw new ArgumentException("Dự án phải có ít nhất một thành viên.", nameof(members));

        SetProperty(ref _title, $"Nhóm dự án {title}", nameof(Title));
        SetProperty(ref _context, $"Dự án học tập · {title}", nameof(Context));
        if (ProjectId != projectId)
        {
            ProjectId = projectId;
            OnPropertyChanged(nameof(ProjectId));
        }

        foreach (var member in updatedMembers)
        {
            if (!Members.Contains(member, StringComparer.OrdinalIgnoreCase))
                Members.Add(member);
        }

        foreach (var existing in Members.ToArray())
        {
            var index = Members.IndexOf(existing);
            var updated = updatedMembers.FirstOrDefault(member =>
                string.Equals(member, existing, StringComparison.OrdinalIgnoreCase));
            if (updated is null)
                Members.RemoveAt(index);
            else if (!string.Equals(updated, existing, StringComparison.Ordinal))
                Members[index] = updated;
        }
    }
}

