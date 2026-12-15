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
        SwitchRoleCommand = new AsyncRelayCommand(async () =>
        {
            if (SwitchRoleRequested is not null)
                await SwitchRoleRequested();
        });
        LogoutCommand = new AsyncRelayCommand(async () =>
        {
            if (LogoutRequested is not null)
                await LogoutRequested();
        });
    }

    public string RoleName { get; }
    public string Description { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public ObservableCollection<string> MenuItems { get; }
    public ObservableCollection<DashboardMetric> Metrics { get; }
    public ObservableCollection<DashboardActivity> Activities { get; }
    public ObservableCollection<DashboardShortcut> Shortcuts { get; }
    public AsyncRelayCommand SwitchRoleCommand { get; }
    public AsyncRelayCommand LogoutCommand { get; }

    public event Func<Task>? SwitchRoleRequested;
    public event Func<Task>? LogoutRequested;
}

