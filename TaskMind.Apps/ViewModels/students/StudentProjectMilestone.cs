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

public sealed class StudentProjectMilestone(string title, string dueAt, IEnumerable<StudentProjectTask> tasks)
    : ViewModelBase
{
    public string Title { get; } = title;
    public string DueAt { get; } = dueAt;
    public ObservableCollection<StudentProjectTask> Tasks { get; } = new(tasks);
    public int ProgressPercent
    {
        get
        {
            var totalWeight = Tasks.Sum(task => task.Weight);
            return totalWeight == 0
                ? 0
                : (int)Math.Round(
                    (double)Tasks.Where(task => task.IsCompleted).Sum(task => task.Weight) / totalWeight * 100,
                    MidpointRounding.AwayFromZero);
        }
    }
    public string ProgressLabel =>
        $"{Tasks.Count(task => task.IsCompleted)}/{Tasks.Count} yêu cầu · " +
        $"{Tasks.Where(task => task.IsCompleted).Sum(task => task.Weight)}/{Tasks.Sum(task => task.Weight)} điểm";
    public void RefreshProgress()
    {
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(ProgressLabel));
    }
}

