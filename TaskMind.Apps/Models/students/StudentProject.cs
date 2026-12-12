using System.Collections.ObjectModel;
using System.ComponentModel;

namespace TaskMind.Apps.Models.Students;

public sealed class StudentProject : INotifyPropertyChanged
{
    private string _status;

    public StudentProject(
        Guid id,
        string title,
        string description,
        string courseName,
        string role,
        string status,
        string updatedAt,
        IEnumerable<StudentProjectMember> members,
        IEnumerable<StudentProjectMilestone> milestones)
    {
        Id = id;
        Title = title;
        Description = description;
        CourseName = courseName;
        Role = role;
        _status = status;
        UpdatedAt = updatedAt;
        Members = members.ToArray();
        Milestones = new(milestones);
        foreach (var task in Milestones.SelectMany(milestone => milestone.Tasks))
            task.PropertyChanged += OnTaskPropertyChanged;
    }

    public Guid Id { get; }
    public string Title { get; }
    public string Description { get; }
    public string CourseName { get; }
    public string Role { get; }
    public string Status => _status;
    public string UpdatedAt { get; private set; }
    public IReadOnlyList<StudentProjectMember> Members { get; private set; }
    public ObservableCollection<StudentProjectMilestone> Milestones { get; }
    public ObservableCollection<StudentProjectSourceEnvironment> SourceEnvironments { get; } = [];
    public event PropertyChangedEventHandler? PropertyChanged;

    public void UpdateMembers(IEnumerable<StudentProjectMember> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        Members = members.ToArray();
        OnPropertyChanged(nameof(Members));
    }

    public void UpdateStatus(string status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(status);
        if (string.Equals(_status, status, StringComparison.Ordinal))
            return;

        _status = status;
        OnPropertyChanged(nameof(Status));
    }

    public void UpdateMilestones(IEnumerable<StudentProjectMilestone> milestones, string updatedAt)
    {
        ArgumentNullException.ThrowIfNull(milestones);
        foreach (var task in Milestones.SelectMany(milestone => milestone.Tasks))
            task.PropertyChanged -= OnTaskPropertyChanged;

        Milestones.Clear();
        foreach (var milestone in milestones)
        {
            Milestones.Add(milestone);
            foreach (var task in milestone.Tasks)
                task.PropertyChanged += OnTaskPropertyChanged;
        }

        UpdatedAt = updatedAt;
        OnPropertyChanged(nameof(UpdatedAt));
        OnPropertyChanged(nameof(ProgressPercent));
    }

    public int ProgressPercent
    {
        get
        {
            var tasks = Milestones.SelectMany(milestone => milestone.Tasks).ToArray();
            var totalWeight = tasks.Sum(task => task.Weight);
            return totalWeight == 0
                ? 0
                : (int)Math.Round(
                    (double)tasks.Where(task => task.IsCompleted).Sum(task => task.Weight) / totalWeight * 100,
                    MidpointRounding.AwayFromZero);
        }
    }

    private void OnTaskPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StudentProjectTask.IsCompleted))
            OnPropertyChanged(nameof(ProgressPercent));
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

