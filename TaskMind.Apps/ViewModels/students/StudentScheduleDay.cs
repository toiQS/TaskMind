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

public sealed class StudentScheduleDay(DateTime date) : ViewModelBase
{
    private bool _isToday;
    public DateTime Date { get; } = date;
    public string DayName => Date.ToString("ddd", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    public string DayNumber => Date.ToString("dd");
    public ObservableCollection<StudentScheduleEvent> Events { get; } = [];
    public bool IsToday
    {
        get => _isToday;
        set => SetProperty(ref _isToday, value);
    }
}

