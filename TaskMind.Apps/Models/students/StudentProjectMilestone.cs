using System.Collections.ObjectModel;
using System.ComponentModel;

namespace TaskMind.Apps.Models.Students;

public sealed class StudentProjectMilestone(string title, string dueAt, IEnumerable<StudentProjectTask> tasks)
    : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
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

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

