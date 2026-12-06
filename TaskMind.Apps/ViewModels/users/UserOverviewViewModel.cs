using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserOverviewViewModel : ViewModelBase
{
    public UserOverviewViewModel()
    {
        Metrics =
        [
            new("Kinh nghiệm", "3", "1 đào tạo · 2 doanh nghiệp"),
            new("Kỹ năng", "8", "5 kỹ năng đã xác nhận"),
            new("Việc làm phù hợp", "6", "3 mới trong tuần"),
            new("Đánh giá trung bình", "4.6/5", "Từ 5 đánh giá")
        ];
        Activities =
        [
            "Đã cập nhật kỹ năng .NET",
            "Ứng tuyển Junior .NET Developer",
            "Nhận đánh giá mới từ quản lý dự án",
            "Hoàn thành bài kiểm tra SQL"
        ];
    }

    public ObservableCollection<UserMetric> Metrics { get; }
    public ObservableCollection<string> Activities { get; }
}

