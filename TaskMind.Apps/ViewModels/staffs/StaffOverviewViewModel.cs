using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffOverviewViewModel : ViewModelBase
{
    public StaffOverviewViewModel()
    {
        Metrics =
        [
            new("Dự án tham gia", "4", "2 dự án có cập nhật mới", "D"),
            new("Đơn ứng tuyển", "3", "1 đơn đang được xem xét", "U"),
            new("Hội thoại chưa đọc", "5", "Từ các nhóm làm việc", "H"),
            new("Lời mời dự án", "2", "Đang chờ phản hồi", "M")
        ];
        Activities =
        [
            new("Dự án GreenTech", "Nhóm vừa cập nhật tiến độ dự án.", "Cập nhật mới", "12 phút trước"),
            new("Đơn ứng tuyển", "Backend Developer · Hồ sơ đang được xem.", "Đang xử lý", "Hôm nay"),
            new("Lời mời tham gia dự án", "Ứng dụng quản lý lớp học.", "Chờ phản hồi", "Hôm nay")
        ];
    }

    public ObservableCollection<StaffOverviewMetric> Metrics { get; }
    public ObservableCollection<StaffActivity> Activities { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

