using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Services;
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
    private string _dataNotice = "Đang tải dữ liệu API...";

    public string DataNotice
    {
        get => _dataNotice;
        protected set => SetProperty(ref _dataNotice, value);
    }
    public ObservableCollection<string> MenuItems { get; }
    public ObservableCollection<DashboardMetric> Metrics { get; }
    public ObservableCollection<DashboardActivity> Activities { get; }
    public ObservableCollection<DashboardShortcut> Shortcuts { get; }
    public RelayCommand SwitchRoleCommand { get; }
    public RelayCommand LogoutCommand { get; }

    public event Action? SwitchRoleRequested;
    public event Action? LogoutRequested;

    public async Task LoadDashboardAsync(string role)
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<DashboardResponse>(
                "dashboards/" + Uri.EscapeDataString(role));
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Metrics.Clear();
            foreach (var metric in response.Data.Metrics)
                Metrics.Add(new DashboardMetric(metric.Label, metric.Value, metric.Trend, ""));

            Activities.Clear();
            foreach (var activity in response.Data.Activities)
                Activities.Add(new DashboardActivity(activity.Title, activity.Description, "", activity.OccurredAt.ToString("g")));

            Shortcuts.Clear();
            foreach (var shortcut in response.Data.Shortcuts)
                Shortcuts.Add(new DashboardShortcut(shortcut.Label, shortcut.Route, "→"));

            DataNotice = "DỮ LIỆU TỪ API";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải bảng điều khiển đã hết thời gian chờ.";
        }
    }

    public sealed record DashboardResponse(
        string Role,
        IReadOnlyList<DashboardMetricResponse> Metrics,
        IReadOnlyList<DashboardActivityResponse> Activities,
        IReadOnlyList<DashboardShortcutResponse> Shortcuts);

    public sealed record DashboardMetricResponse(string Label, string Value, string Trend);
    public sealed record DashboardActivityResponse(string Title, string Description, DateTimeOffset OccurredAt);
    public sealed record DashboardShortcutResponse(string Label, string Route);
}

