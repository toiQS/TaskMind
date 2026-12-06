using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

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
    }

    public ObservableCollection<TeacherMetric> Metrics { get; }
    public ObservableCollection<TeacherActivity> Activities { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

