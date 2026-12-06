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

public sealed class StudentProjectTask(
    string title,
    bool isCompleted,
    string assigneeName = "",
    int weight = 1) : ViewModelBase
{
    private bool _isCompleted = isCompleted;

    public string Title { get; } = title;
    public string AssigneeName { get; } = assigneeName;
    public int Weight { get; } = weight;
    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }
}

