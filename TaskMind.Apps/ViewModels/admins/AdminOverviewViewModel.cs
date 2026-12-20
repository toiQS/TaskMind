using TaskMind.Apps.Models;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminOverviewViewModel : AdminCategoryViewModel
{
    private string _dataNotice = "Đang tải tổng quan Admin từ máy chủ…";

    public AdminOverviewViewModel() : base(
        "Tổng quan hệ thống",
        "Số liệu tổng hợp theo phạm vi Admin hệ thống; doanh thu chỉ tính hóa đơn đã Paid.",
        "10 hóa đơn gần đây",
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        _ = LoadDashboardAsync();
    }

    public override string DataNotice
    {
        get => _dataNotice;
    }

    private async Task LoadDashboardAsync()
    {
        try
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var from = new DateOnly(today.Year, today.Month, 1);
            var dashboardTask = AdminApiSupport.GetDataAsync<AdminApiSupport.DashboardDto>("admin/dashboard");
            var projectsTask = AdminApiSupport.GetDataAsync<AdminApiSupport.DashboardDto>("admin/dashboard/projects");
            var accountsTask = AdminApiSupport.GetDataAsync<AdminApiSupport.DashboardDto>("admin/dashboard/accounts");
            var invoicesTask = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.InvoiceDto>>(
                "admin/dashboard/recent-invoices?pageSize=10");
            var revenueTask = AdminApiSupport.GetDataAsync<AdminApiSupport.ReportDto>(
                $"admin/dashboard/revenue?from={from:yyyy-MM-dd}&to={today:yyyy-MM-dd}&groupBy=month");
            await Task.WhenAll(dashboardTask, projectsTask, accountsTask, invoicesTask, revenueTask);

            var metrics = dashboardTask.Result.Metrics
                .Concat(projectsTask.Result.Metrics)
                .Concat(accountsTask.Result.Metrics)
                .Select(item => new DashboardMetric(item.Label, item.Value, item.Trend, string.Empty))
                .ToList();
            if (revenueTask.Result.Total.HasValue)
                metrics.Add(new DashboardMetric(
                    "Doanh thu kỳ hiện tại",
                    $"{revenueTask.Result.Total.Value:N0} VND",
                    $"{from:MM/yyyy} · API báo cáo doanh thu",
                    "₫"));
            Metrics.Clear();
            foreach (var metric in metrics)
                Metrics.Add(metric);

            Records.Clear();
            foreach (var invoice in invoicesTask.Result.Items)
                Records.Add(new DashboardActivity(
                    invoice.Number,
                    $"{invoice.CustomerName} · {invoice.Amount:N0} VND · hạn {invoice.DueDate:dd/MM/yyyy}",
                    invoice.Status,
                    invoice.DueDate.ToString("dd/MM/yyyy")));
            Shortcuts.Clear();
            foreach (var shortcut in dashboardTask.Result.Shortcuts)
                Shortcuts.Add(new DashboardShortcut(shortcut.Label, shortcut.Route, string.Empty));
            _dataNotice = "Tổng quan, tài khoản, dự án, doanh thu và hóa đơn gần đây được tải từ API.";
            OnPropertyChanged(nameof(DataNotice));
        }
        catch (Exception exception)
        {
            Metrics.Clear();
            Records.Clear();
            Shortcuts.Clear();
            _dataNotice = $"Không thể tải tổng quan Admin từ API: {exception.Message}";
            OnPropertyChanged(nameof(DataNotice));
        }
    }
}
