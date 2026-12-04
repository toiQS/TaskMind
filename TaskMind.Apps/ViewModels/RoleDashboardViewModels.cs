using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public abstract class RoleDashboardViewModel : ViewModelBase
{
    protected RoleDashboardViewModel(
        string roleName,
        string description,
        IEnumerable<string> menuItems,
        IEnumerable<DashboardMetric> metrics,
        IEnumerable<DashboardActivity> activities,
        IEnumerable<DashboardShortcut> shortcuts)
    {
        RoleName = roleName;
        Description = description;
        MenuItems = new ObservableCollection<string>(menuItems);
        Metrics = new ObservableCollection<DashboardMetric>(metrics);
        Activities = new ObservableCollection<DashboardActivity>(activities);
        Shortcuts = new ObservableCollection<DashboardShortcut>(shortcuts);
        SwitchRoleCommand = new RelayCommand(_ => SwitchRoleRequested?.Invoke());
        LogoutCommand = new RelayCommand(_ => LogoutRequested?.Invoke());
    }

    public string RoleName { get; }
    public string Description { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public ObservableCollection<string> MenuItems { get; }
    public ObservableCollection<DashboardMetric> Metrics { get; }
    public ObservableCollection<DashboardActivity> Activities { get; }
    public ObservableCollection<DashboardShortcut> Shortcuts { get; }
    public RelayCommand SwitchRoleCommand { get; }
    public RelayCommand LogoutCommand { get; }

    public event Action? SwitchRoleRequested;
    public event Action? LogoutRequested;
}

