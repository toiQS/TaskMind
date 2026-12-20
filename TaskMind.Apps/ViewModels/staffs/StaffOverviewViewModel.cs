using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffOverviewViewModel : ViewModelBase
{
    public StaffOverviewViewModel(string role = "Staff")
    {
        Metrics = [];
        Activities = [];
        _ = LoadAsync(role);
    }

    public ObservableCollection<StaffOverviewMetric> Metrics { get; }
    public ObservableCollection<StaffActivity> Activities { get; }
    private string _dataNotice = "Đang tải tổng quan từ API...";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    private async Task LoadAsync(string role)
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<DashboardResponse>(
                $"dashboards/{Uri.EscapeDataString(role)}");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Metrics.Clear();
            foreach (var metric in response.Data.Metrics)
                Metrics.Add(new(metric.Label, metric.Value, metric.Trend, ""));
            Activities.Clear();
            foreach (var activity in response.Data.Activities)
                Activities.Add(new(activity.Title, activity.Description, "", activity.OccurredAt.ToLocalTime().ToString("g")));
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
    public sealed record DashboardActivityResponse(string Title, string Description, DateTimeOffset OccurredAt);
}

