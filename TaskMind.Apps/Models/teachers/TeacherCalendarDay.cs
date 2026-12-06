using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed class TeacherCalendarDay(DateTime date) : ViewModelBase
{
    private bool _isSelected;

    public DateTime Date { get; } = date;
    public string DayName => Date.ToString("ddd").ToUpperInvariant();
    public string DayNumber => Date.ToString("dd");
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

