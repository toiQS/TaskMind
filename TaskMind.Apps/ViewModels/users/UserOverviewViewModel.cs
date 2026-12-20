using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserOverviewViewModel : ViewModelBase
{
    public UserOverviewViewModel()
    {
        Metrics = [];
        Activities = [];
        _ = LoadAsync();
    }

    public ObservableCollection<UserMetric> Metrics { get; }
    public ObservableCollection<string> Activities { get; }
    private string _dataNotice = "Đang tải tổng quan từ API...";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    private async Task LoadAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<DashboardResponse>("dashboards/User");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Metrics.Clear();
            foreach (var metric in response.Data.Metrics)
                Metrics.Add(new(metric.Label, metric.Value, metric.Trend));
            Activities.Clear();
            foreach (var activity in response.Data.Activities)
                Activities.Add($"{activity.Title}: {activity.Description}");
            DataNotice = "Tổng quan được tải từ API.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải tổng quan đã hết thời gian chờ.";
        }
    }

    public sealed record DashboardResponse(
        IReadOnlyList<DashboardMetricResponse> Metrics,
        IReadOnlyList<DashboardActivityResponse> Activities);
    public sealed record DashboardMetricResponse(string Label, string Value, string Trend);
    public sealed record DashboardActivityResponse(string Title, string Description);
}

