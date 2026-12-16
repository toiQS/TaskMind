using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed class UserConversation : INotifyPropertyChanged
{
    private string _title;
    private string _context;

    public UserConversation(
        string title,
        string context,
        IEnumerable<UserConversationMember> members,
        IEnumerable<UserConversationMessage> messages,
        Guid? projectId = null)
    {
        _title = title;
        _context = context;
        Members = new(members);
        Messages = new(messages);
        ProjectId = projectId;
    }

    public string Title => _title;
    public string Context => _context;
    public ObservableCollection<UserConversationMember> Members { get; }
    public ObservableCollection<UserConversationMessage> Messages { get; }
    public Guid? ProjectId { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public void SyncProject(Guid projectId, string title, IEnumerable<UserConversationMember> members)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(members);

        var updatedMembers = members.Distinct().ToArray();
        if (updatedMembers.Length == 0)
            throw new ArgumentException("Dự án phải có ít nhất một thành viên.", nameof(members));

        var updatedTitle = $"Dự án cá nhân · {title}";
        if (!string.Equals(_title, updatedTitle, StringComparison.Ordinal))
        {
            _title = updatedTitle;
            OnPropertyChanged(nameof(Title));
        }
        if (!string.Equals(_context, "Dự án cá nhân", StringComparison.Ordinal))
        {
            _context = "Dự án cá nhân";
            OnPropertyChanged(nameof(Context));
        }
        if (ProjectId != projectId)
        {
            ProjectId = projectId;
            OnPropertyChanged(nameof(ProjectId));
        }

        foreach (var member in updatedMembers)
        {
            if (!Members.Contains(member))
                Members.Add(member);
        }

        foreach (var existing in Members.ToArray())
        {
            var index = Members.IndexOf(existing);
            var updated = updatedMembers.FirstOrDefault(member => member.Name == existing.Name);
            if (updated is null)
                Members.RemoveAt(index);
            else if (updated != existing)
                Members[index] = updated;
        }
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
