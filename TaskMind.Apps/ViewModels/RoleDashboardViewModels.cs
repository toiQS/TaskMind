using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public sealed record DashboardMetric(
    string Title,
    string Value,
    string Caption,
    string Symbol);

public sealed record DashboardActivity(
    string Title,
    string Detail,
    string Status,
    string Time);

public sealed record DashboardShortcut(
    string Title,
    string Description,
    string Symbol);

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
    }

    public string RoleName { get; }
    public string Description { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public ObservableCollection<string> MenuItems { get; }
    public ObservableCollection<DashboardMetric> Metrics { get; }
    public ObservableCollection<DashboardActivity> Activities { get; }
    public ObservableCollection<DashboardShortcut> Shortcuts { get; }
}

public sealed class AdminDashboardViewModel : RoleDashboardViewModel
{
    public AdminDashboardViewModel() : base(
        "Quản trị hệ thống",
        "Theo dõi tình hình chung, phê duyệt tổ chức và vận hành nền tảng.",
        ["Tổng quan", "Tài khoản", "Tổ chức", "Dự án", "Kỹ năng", "Hóa đơn"],
        [
            new("Tổng tài khoản", "1.284", "+8% tháng này", "U"),
            new("Yêu cầu tổ chức", "12", "Cần xem xét", "O"),
            new("Dự án hoạt động", "48", "Trên toàn hệ thống", "P"),
            new("Doanh thu tháng", "128,5 tr", "+12% tháng này", "₫")
        ],
        [
            new("Yêu cầu thành lập doanh nghiệp", "Công ty Ánh Dương · Hồ sơ đăng ký", "Chờ duyệt", "10 phút trước"),
            new("Đề xuất kỹ năng mới", "Phân tích dữ liệu · Ứng viên đề xuất", "Chờ duyệt", "35 phút trước"),
            new("Hóa đơn nền tảng", "Hóa đơn doanh nghiệp tháng 11", "Đang xử lý", "1 giờ trước")
        ],
        [
            new("Duyệt tổ chức", "Xem yêu cầu doanh nghiệp và trường học.", "O"),
            new("Quản lý kỹ năng", "Rà soát đề xuất và danh mục kỹ năng.", "K"),
            new("Báo cáo hệ thống", "Tổng quan tài khoản, dự án và doanh thu.", "B")
        ])
    {
    }
}

public sealed class AdminCompanyDashboardViewModel : RoleDashboardViewModel
{
    public AdminCompanyDashboardViewModel() : base(
        "Quản trị doanh nghiệp",
        "Quản lý dự án, đội ngũ, tuyển dụng và hợp đồng của doanh nghiệp.",
        ["Tổng quan", "Dự án", "Nhân sự", "Tuyển dụng", "Hợp đồng"],
        [
            new("Dự án đang chạy", "12", "3 dự án gần hoàn thành", "P"),
            new("Thành viên", "34", "Đội ngũ doanh nghiệp", "T"),
            new("Tin tuyển dụng", "5", "2 tin đang mở", "J"),
            new("Hợp đồng", "8", "1 cần theo dõi", "H")
        ],
        [
            new("Ứng viên mới", "Vị trí Product Designer · 4 hồ sơ", "Mới", "18 phút trước"),
            new("Cập nhật dự án", "Nền tảng học tập · Có bản cập nhật mới", "Đang chạy", "45 phút trước"),
            new("Hợp đồng trao đổi", "Dự án GreenTech · Chờ xác nhận", "Cần xử lý", "2 giờ trước")
        ],
        [
            new("Quản lý dự án", "Theo dõi thành viên và tiến độ dự án.", "P"),
            new("Tuyển dụng", "Quản lý tin đăng và hồ sơ ứng tuyển.", "J"),
            new("Hợp đồng", "Theo dõi hợp đồng và hóa đơn.", "H")
        ])
    {
    }
}

public sealed class AdminSchoolDashboardViewModel : RoleDashboardViewModel
{
    public AdminSchoolDashboardViewModel() : base(
        "Quản trị trường học",
        "Theo dõi khóa học, giáo viên, học viên và hoạt động đánh giá.",
        ["Tổng quan", "Khóa học", "Giáo viên", "Học viên", "Đánh giá"],
        [
            new("Khóa học", "18", "4 khóa đang tuyển sinh", "K"),
            new("Học viên", "642", "Đang theo học", "H"),
            new("Giáo viên", "38", "Đội ngũ giảng dạy", "G"),
            new("Bài đánh giá", "7", "Đang mở", "Đ")
        ],
        [
            new("Lớp Lập trình .NET", "Cô Minh · 28 học viên", "Đang diễn ra", "Hôm nay"),
            new("Bài kiểm tra cuối khóa", "Khóa UI/UX căn bản · 16 bài nộp", "Chờ chấm", "Hôm nay"),
            new("Lời mời giáo viên", "Ứng viên Nguyễn Hoàng · Bộ môn Công nghệ", "Đang chờ", "Hôm qua")
        ],
        [
            new("Quản lý khóa học", "Tổ chức khóa học và phân công giáo viên.", "K"),
            new("Danh sách học viên", "Theo dõi ghi danh và tình trạng học tập.", "H"),
            new("Bài đánh giá", "Tạo đề và theo dõi bài nộp.", "Đ")
        ])
    {
    }
}

public sealed class StaffDashboardViewModel : RoleDashboardViewModel
{
    public StaffDashboardViewModel() : base(
        "Nhân viên",
        "Theo dõi công việc phối hợp, dự án và hoạt động tuyển dụng của tổ chức.",
        ["Tổng quan", "Dự án", "Tuyển dụng", "Tin nhắn", "Hồ sơ"],
        [
            new("Dự án tham gia", "4", "2 có cập nhật mới", "P"),
            new("Hồ sơ ứng tuyển", "16", "Trong các tin tuyển dụng", "H"),
            new("Lời mời", "3", "Cần phản hồi", "M"),
            new("Tin nhắn mới", "5", "Từ nhóm dự án", "T")
        ],
        [
            new("Dự án GreenTech", "Nhóm vừa cập nhật bản tiến độ", "Cập nhật mới", "12 phút trước"),
            new("Ứng viên vị trí QA", "Có 2 hồ sơ mới cần xem xét", "Mới", "40 phút trước"),
            new("Lời mời tham gia dự án", "Ứng dụng quản lý lớp học", "Chờ phản hồi", "Hôm nay")
        ],
        [
            new("Dự án của tôi", "Mở không gian dự án và tài nguyên.", "P"),
            new("Tuyển dụng", "Xem hồ sơ ứng viên và tin đăng.", "H"),
            new("Tin nhắn", "Trao đổi cùng các nhóm làm việc.", "T")
        ])
    {
    }
}

public sealed class TeacherDashboardViewModel : RoleDashboardViewModel
{
    public TeacherDashboardViewModel() : base(
        "Giáo viên",
        "Quản lý lớp học, bài đánh giá và tiến độ phát triển của học viên.",
        ["Tổng quan", "Khóa học", "Bài đánh giá", "Kỹ năng", "Tin nhắn"],
        [
            new("Khóa học phụ trách", "4", "2 lớp đang diễn ra", "K"),
            new("Học viên", "126", "Trong các khóa học", "H"),
            new("Bài cần chấm", "9", "Bài nộp mới", "Đ"),
            new("Yêu cầu kỹ năng", "3", "Cần xem xét", "K")
        ],
        [
            new("Bài kiểm tra .NET", "Lớp Backend cơ bản · 6 bài nộp", "Chờ chấm", "20 phút trước"),
            new("Yêu cầu nâng cấp kỹ năng", "Trần Minh · C# trung cấp", "Chờ duyệt", "1 giờ trước"),
            new("Lớp UI/UX căn bản", "Buổi học tiếp theo · 14:00", "Sắp diễn ra", "Hôm nay")
        ],
        [
            new("Khóa học", "Xem lớp học và danh sách học viên.", "K"),
            new("Bài đánh giá", "Tạo đề, xem bài nộp và chấm điểm.", "Đ"),
            new("Phản hồi kỹ năng", "Đánh giá yêu cầu phát triển kỹ năng.", "K")
        ])
    {
    }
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
