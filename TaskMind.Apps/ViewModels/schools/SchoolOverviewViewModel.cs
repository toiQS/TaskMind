using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolOverviewViewModel : ViewModelBase
{
    public SchoolOverviewViewModel()
    {
        Metrics =
        [
            new("Phòng ban", "6", "Các đơn vị đang hoạt động", "P"),
            new("Lớp học", "24", "18 lớp đang diễn ra", "L"),
            new("Bộ môn", "8", "Chương trình đào tạo", "B"),
            new("Hội thoại mới", "5", "Trao đổi trong hôm nay", "H")
        ];
        Activities =
        [
            new("Phòng Công nghệ", "Đã cập nhật kế hoạch học kỳ mới.", "Đã cập nhật", "10 phút trước"),
            new("Lớp Lập trình .NET", "Cô Minh · 28 học viên", "Đang diễn ra", "Hôm nay"),
            new("Bộ môn Thiết kế", "Đã phân công giảng viên phụ trách.", "Hoàn thành", "Hôm qua")
        ];
        _ = LoadAsync();
    }

    public ObservableCollection<SchoolMetric> Metrics { get; }
    public ObservableCollection<SchoolActivity> Activities { get; }
    public string DataNotice { get; private set; } = "Đang tải tổng quan từ API...";

    private async Task LoadAsync()
    {
        var response = await ApiServices.Shared.GetAsync<RoleDashboardViewModel.DashboardResponse>("dashboards/School");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API; " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        Metrics.Clear();
        foreach (var item in response.Data.Metrics)
            Metrics.Add(new SchoolMetric(item.Label, item.Value, item.Trend, ""));
        Activities.Clear();
        foreach (var item in response.Data.Activities)
            Activities.Add(new SchoolActivity(item.Title, item.Description, "", item.OccurredAt.ToString("g")));
        DataNotice = "DỮ LIỆU TỪ API";
        OnPropertyChanged(nameof(DataNotice));
    }
}

