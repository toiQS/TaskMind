using System.ComponentModel;

namespace TaskMind.Apps.Models.Students;

public sealed class StudentProjectTask(
    string title,
    bool isCompleted,
    string assigneeName = "",
    int weight = 1) : INotifyPropertyChanged
{
    private bool _isCompleted = isCompleted;

    public event PropertyChangedEventHandler? PropertyChanged;
    public string Title { get; } = title;
    public string AssigneeName { get; } = assigneeName;
    public int Weight { get; } = weight;
    public bool IsCompleted
    {
        get => _isCompleted;
        set
        {
            if (_isCompleted == value)
                return;

            _isCompleted = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCompleted)));
        }
    }
}

