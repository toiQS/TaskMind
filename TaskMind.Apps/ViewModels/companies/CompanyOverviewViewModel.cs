using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyOverviewViewModel : ViewModelBase
{
    public CompanyOverviewViewModel()
    {
        Metrics =
        [
            new("Dự án đang chạy", "12", "3 dự án gần hoàn thành", "D"),
            new("Thành viên", "34", "Đội ngũ doanh nghiệp", "N"),
            new("Tin tuyển dụng", "5", "2 tin đang mở", "T"),
            new("Hợp đồng", "8", "1 cần theo dõi", "H")
        ];
        Activities =
        [
            new("Ứng viên mới", "Product Designer · 4 hồ sơ ứng tuyển", "Mới", "18 phút trước"),
            new("Cập nhật dự án", "Nền tảng học tập · Có bản cập nhật mới", "Đang chạy", "45 phút trước"),
            new("Hợp đồng trao đổi", "Dự án GreenTech · Chờ xác nhận", "Cần xử lý", "2 giờ trước")
        ];
    }

    public ObservableCollection<CompanyDashboardMetric> Metrics { get; }
    public ObservableCollection<CompanyActivity> Activities { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

