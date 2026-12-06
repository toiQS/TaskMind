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

public sealed class StudentProjectDetailsViewModel : ViewModelBase
{
    private string _selectedTab = "Overview";

    public StudentProjectDetailsViewModel(StudentProject project)
    {
        Project = project;
        SelectTabCommand = new RelayCommand(SelectTab);
        foreach (var milestone in Project.Milestones)
        {
            foreach (var task in milestone.Tasks)
                task.PropertyChanged += (_, _) =>
                {
                    milestone.RefreshProgress();
                    OnPropertyChanged(nameof(OverallProgressPercent));
                };
        }
    }

    public StudentProject Project { get; }
    public RelayCommand SelectTabCommand { get; }
    public bool IsOverviewSelected => _selectedTab == "Overview";
    public bool IsMembersSelected => _selectedTab == "Members";
    public bool IsProgressSelected => _selectedTab == "Progress";
    public int OverallProgressPercent
    {
        get
        {
            var tasks = Project.Milestones.SelectMany(milestone => milestone.Tasks).ToArray();
            return tasks.Length == 0 ? 0 : (int)Math.Round(tasks.Count(task => task.IsCompleted) * 100d / tasks.Length);
        }
    }

    private void SelectTab(object? parameter)
    {
        if (parameter is not string tab || tab is not ("Overview" or "Members" or "Progress"))
            throw new ArgumentException("Danh mục chi tiết dự án không hợp lệ.", nameof(parameter));
        _selectedTab = tab;
        OnPropertyChanged(nameof(IsOverviewSelected));
        OnPropertyChanged(nameof(IsMembersSelected));
        OnPropertyChanged(nameof(IsProgressSelected));
    }
}

