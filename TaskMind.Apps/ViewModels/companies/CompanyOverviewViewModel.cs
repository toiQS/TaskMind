using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyOverviewViewModel : ViewModelBase
{
    private string _dataNotice = "Đang tải dữ liệu từ API...";

    public CompanyOverviewViewModel()
    {
        Metrics = [];
        Activities = [];
        _ = LoadAsync();
    }

    public ObservableCollection<CompanyDashboardMetric> Metrics { get; }
    public ObservableCollection<CompanyActivity> Activities { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    private async Task LoadAsync()
    {
        if (CompanyApiContext.CompanyId is not { } companyId)
        {
            DataNotice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var dashboard = await CompanyApiContext.GetRequiredAsync<RoleDashboardViewModel.DashboardResponse>(
                $"companies/{companyId:D}/dashboard");
            Metrics.Clear();
            foreach (var metric in dashboard.Metrics)
                Metrics.Add(new(metric.Label, metric.Value, metric.Trend, ""));

            Activities.Clear();
            foreach (var activity in dashboard.Activities)
                Activities.Add(new(activity.Title, activity.Description, "", activity.OccurredAt.ToString("g")));
            DataNotice = "DỮ LIỆU TỪ API";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
        }
    }
}

