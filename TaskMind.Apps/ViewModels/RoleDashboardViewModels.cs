using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public abstract class RoleDashboardViewModel : ViewModelBase
{
    protected RoleDashboardViewModel(
        string roleName,
        string description,
        IEnumerable<string> menuItems,
        IEnumerable<DashboardMetric> metrics,
        IEnumerable<DashboardActivity> activities,
        IEnumerable<DashboardShortcut> shortcuts)
    {
        RoleName = roleName;
        Description = description;
        MenuItems = new ObservableCollection<string>(menuItems);
        Metrics = new ObservableCollection<DashboardMetric>(metrics);
        Activities = new ObservableCollection<DashboardActivity>(activities);
        Shortcuts = new ObservableCollection<DashboardShortcut>(shortcuts);
        SwitchRoleCommand = new RelayCommand(_ => SwitchRoleRequested?.Invoke());
        LogoutCommand = new RelayCommand(_ => LogoutRequested?.Invoke());
    }

    public string RoleName { get; }
    public string Description { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public ObservableCollection<string> MenuItems { get; }
    public ObservableCollection<DashboardMetric> Metrics { get; }
    public ObservableCollection<DashboardActivity> Activities { get; }
    public ObservableCollection<DashboardShortcut> Shortcuts { get; }
    public RelayCommand SwitchRoleCommand { get; }
    public RelayCommand LogoutCommand { get; }

    public event Action? SwitchRoleRequested;
    public event Action? LogoutRequested;
}

public sealed class StudentDashboardViewModel : RoleDashboardViewModel
{
    public StudentDashboardViewModel() : base(
        "Học viên",
        "Tiếp tục khóa học, hoàn thành bài đánh giá và theo dõi mục tiêu kỹ năng.",
        ["Tổng quan", "Khóa học", "Dự án", "Kỹ năng", "Chứng chỉ"],
        [
            new("Khóa học của tôi", "3", "1 bài học đang tiếp tục", "K"),
            new("Dự án tham gia", "2", "Có hoạt động mới", "P"),
            new("Bài đánh giá", "2", "Sắp đến hạn", "Đ"),
            new("Chứng chỉ", "1", "Đã được cấp", "C")
        ],
        [
            new("Bài kiểm tra C# cơ bản", "Khóa Lập trình .NET · Hạn nộp 30/11", "Sắp đến hạn", "Hôm nay"),
            new("Dự án GreenTech", "Nhóm đã giao nhiệm vụ mới", "Cập nhật mới", "35 phút trước"),
            new("Chứng chỉ UI/UX", "Chứng chỉ đã sẵn sàng trong hồ sơ", "Hoàn thành", "Hôm qua")
        ],
        [
            new("Tiếp tục học", "Quay lại bài học gần nhất.", "K"),
            new("Dự án", "Theo dõi công việc trong nhóm.", "P"),
            new("Kỹ năng", "Cập nhật mục tiêu và lịch sử kỹ năng.", "K")
        ])
    {
    }
}

public sealed class UserDashboardViewModel : RoleDashboardViewModel
{
    public UserDashboardViewModel() : base(
        "Người dùng",
        "Khám phá cơ hội, phát triển hồ sơ và kết nối với cộng đồng TaskMind.",
        ["Tổng quan", "Hồ sơ", "Kỹ năng", "Cơ hội", "Đánh giá"],
        [
            new("Kỹ năng hồ sơ", "6", "2 kỹ năng mới gần đây", "K"),
            new("Dự án", "2", "Đang tham gia", "P"),
            new("Đơn ứng tuyển", "3", "1 đơn đang xem xét", "Ứ"),
            new("Đánh giá", "4,8", "Từ cộng đồng", "★")
        ],
        [
            new("Cơ hội việc làm mới", "Junior .NET Developer · phù hợp hồ sơ", "Gợi ý", "25 phút trước"),
            new("Hồ sơ kỹ năng", "Hoàn thiện mô tả kỹ năng để tăng hiển thị", "Gợi ý", "Hôm nay"),
            new("Đơn ứng tuyển", "Product Intern · Hồ sơ đang được xem", "Đang xử lý", "Hôm qua")
        ],
        [
            new("Cập nhật hồ sơ", "Bổ sung thông tin và kinh nghiệm.", "H"),
            new("Khám phá kỹ năng", "Xem danh mục và đề xuất kỹ năng.", "K"),
            new("Cơ hội nghề nghiệp", "Theo dõi việc làm và đơn ứng tuyển.", "C")
        ])
    {
    }
}
