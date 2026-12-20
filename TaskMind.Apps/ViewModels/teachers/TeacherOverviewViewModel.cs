using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherOverviewViewModel : ViewModelBase
{
    public TeacherOverviewViewModel()
    {
        Metrics =
        [
            new("Lớp đang phụ trách", "4", "2 lớp có lịch trong tuần", "L"),
            new("Học viên", "126", "Đang theo học", "H"),
            new("Bài chờ chấm", "9", "Từ 3 bài đánh giá", "Đ"),
            new("Yêu cầu kỹ năng", "3", "Đang chờ phản hồi", "N")
        ];
        Activities =
        [
            new("Bài kiểm tra .NET", "Lớp Lập trình .NET · 6 bài nộp mới", "Chờ chấm", "20 phút trước"),
            new("Yêu cầu nâng cấp kỹ năng", "Trần Minh · C# trung cấp", "Chờ xem xét", "1 giờ trước"),
            new("Lớp UI/UX căn bản", "Lịch giảng dạy · 14:00", "Sắp diễn ra", "Hôm nay")
        ];
        _ = LoadAsync();
    }

    public ObservableCollection<TeacherMetric> Metrics { get; }
    public ObservableCollection<TeacherActivity> Activities { get; }
    public string DataNotice { get; private set; } = "Đang tải tổng quan từ API...";

    private async Task LoadAsync()
    {
        var response = await ApiServices.Shared.GetAsync<RoleDashboardViewModel.DashboardResponse>("dashboards/Teacher");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API; " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        Metrics.Clear();
        foreach (var item in response.Data.Metrics)
            Metrics.Add(new TeacherMetric(item.Label, item.Value, item.Trend, ""));
        Activities.Clear();
        foreach (var item in response.Data.Activities)
            Activities.Add(new TeacherActivity(item.Title, item.Description, "", item.OccurredAt.ToString("g")));
        DataNotice = "DỮ LIỆU TỪ API";
        OnPropertyChanged(nameof(DataNotice));
    }
}

