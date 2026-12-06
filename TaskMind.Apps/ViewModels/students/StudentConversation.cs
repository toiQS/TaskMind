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
    public StudentConversation(
        string title,
        string context,
        IEnumerable<string> members,
        IEnumerable<StudentConversationMessage> messages)
    {
        Title = title;
        Context = context;
        Members = new(members);
        Messages = new(messages);
        Messages.CollectionChanged += (_, _) => OnPropertyChanged(nameof(LastMessage));
    }

    public string Title { get; }
    public string Context { get; }
    public ObservableCollection<string> Members { get; }
    public ObservableCollection<StudentConversationMessage> Messages { get; }
    public string LastMessage => Messages.Count == 0 ? "Chưa có tin nhắn" : Messages[^1].Content;
    public void AddMessage(string content) => Messages.Add(new("Bạn", content, DateTime.Now));
}

