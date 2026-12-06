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

public sealed class StudentConversationMessage(string sender, string content, DateTime time) : ViewModelBase
{
    public string Sender { get; } = sender;
    public string Content { get; } = content;
    public DateTime Time { get; } = time;
    public string TimeLabel => Time.ToString("HH:mm");
}

