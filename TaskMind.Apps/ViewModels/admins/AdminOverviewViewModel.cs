using TaskMind.Apps.Models;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminOverviewViewModel : AdminCategoryViewModel
{
    public AdminOverviewViewModel() : base(
        "Tổng quan hệ thống",
        "Số liệu tổng hợp theo phạm vi Admin hệ thống; doanh thu chỉ tính hóa đơn đã Paid.",
        "10 hóa đơn gần đây",
        [
            new("Công ty đã duyệt", "68", "Đang tham gia hệ thống", "C"),
            new("Công ty chờ duyệt", "7", "Cần Admin rà soát", "C"),
            new("Trường đã duyệt", "32", "Đang tham gia hệ thống", "T"),
            new("Trường chờ duyệt", "5", "Cần Admin rà soát", "T"),
            new("User", "1.016", "Tài khoản gốc", "U"),
            new("Staff", "82", "Tài khoản liên kết", "S"),
            new("Student", "146", "Tài khoản liên kết", "H"),
            new("Teacher", "40", "Tài khoản liên kết", "G"),
            new("Dự án InProgress", "48", "Đang thực hiện", "P"),
            new("Dự án Paused", "3", "Đang tạm dừng", "Ⅱ"),
            new("Dự án Completed", "16", "Đã hoàn thành", "✓"),
            new("Dự án Cancelled", "2", "Đã hủy", "X"),
            new("Hợp đồng trao đổi Active", "6", "Đang thực hiện", "E"),
            new("Doanh thu Paid tháng này", "34,15 tr", "Chỉ hóa đơn Paid · nhóm theo nguồn/tháng", "₫"),
            new("Hóa đơn gần đây", "10", "Danh sách mới nhất", "H")
        ],
        [
            new("INV-101 · CompanySubscription", "Công ty Sao Mai · gói tháng", "Paid · VND 12.000.000", "10 phút trước"),
            new("INV-100 · ExchangeFee", "Dự án GreenTech · phí trao đổi", "Paid · VND 3.500.000", "35 phút trước"),
            new("INV-099 · SchoolSubscription", "Trường Công nghệ Số · gói học kỳ", "Issued · VND 8.000.000", "1 giờ trước"),
            new("INV-098 · CompanySubscription", "Công ty Ánh Dương · gói tháng", "Overdue · VND 2.000.000", "Hôm qua"),
            new("INV-097 · ExchangeFee", "Dự án nền tảng học tập · phí trao đổi", "Paid · VND 1.250.000", "Hôm qua"),
            new("INV-096 · SchoolSubscription", "Trung tâm Kỹ năng Mở · gói tháng", "Paid · VND 4.500.000", "2 ngày trước"),
            new("INV-095 · CompanySubscription", "Công ty Sao Mai · gói tháng", "Issued · VND 12.000.000", "3 ngày trước"),
            new("INV-094 · ExchangeFee", "Dự án cộng đồng · phí trao đổi", "Paid · VND 900.000", "4 ngày trước"),
            new("INV-093 · CompanySubscription", "Công ty Mặt Trời · gói tháng", "Paid · VND 5.000.000", "5 ngày trước"),
            new("INV-092 · SchoolSubscription", "Trường Công nghệ Số · gói tháng", "Paid · VND 7.000.000", "6 ngày trước")
        ],
        [
            new("Duyệt tổ chức", "Rà soát công ty và trường học đang chờ.", "O"),
            new("Quản lý dự án", "Theo dõi trạng thái và thao tác cưỡng chế.", "P"),
            new("Kiểm duyệt", "Xử lý đánh giá, tuyển dụng và trò chuyện.", "K")
        ])
    {
    }
}
