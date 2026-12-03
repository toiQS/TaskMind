using System.Collections.ObjectModel;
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

public sealed class StaffProjectsViewModel : ViewModelBase
{
    public StaffProjectsViewModel()
    {
        Projects =
        [
            new("Nền tảng GreenTech", "Phát triển giải pháp quản lý năng lượng xanh.",
                "Thành viên · Kỹ sư phần mềm", "Đang thực hiện", "Cập nhật 12 phút trước"),
            new("Ứng dụng quản lý lớp học", "Xây dựng công cụ phối hợp cho lớp học.",
                "Thành viên · Kỹ sư phần mềm", "Đang thực hiện", "Cập nhật hôm qua"),
            new("Cổng thông tin nội bộ", "Tối ưu trải nghiệm và luồng thông tin nhân sự.",
                "Cộng tác viên", "Đang chờ", "Cập nhật 2 ngày trước")
        ];
    }

    public ObservableCollection<StaffProject> Projects { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · TƯƠNG ỨNG DANH SÁCH DỰ ÁN VÀ THÀNH VIÊN";
}

public sealed class StaffRecruitmentViewModel : ViewModelBase
{
    public StaffRecruitmentViewModel()
    {
        Applications =
        [
            new("Backend Developer", "Công ty Sao Mai", "Đang xem xét", "Cập nhật hôm nay"),
            new("Product Designer", "Công ty GreenTech", "Phỏng vấn", "Cập nhật hôm qua"),
            new("QA Engineer", "Công ty Sao Mai", "Đã gửi hồ sơ", "Cập nhật 3 ngày trước")
        ];
    }

    public ObservableCollection<StaffJobApplication> Applications { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

public sealed class StaffConversationsViewModel : ViewModelBase
{
    public StaffConversationsViewModel()
    {
        Conversations =
        [
            new("Nhóm dự án GreenTech", "Dự án · GreenTech",
                "Bản kiểm thử đã sẵn sàng.", "10:42", 2),
            new("Trao đổi tuyển dụng", "Tuyển dụng · Backend Developer",
                "Lịch phỏng vấn đã được xác nhận.", "Hôm qua", 1),
            new("Nhóm quản lý nội bộ", "Doanh nghiệp · Nội bộ",
                "Mọi người cập nhật tiến độ trước cuộc họp nhé.", "Thứ 2", 0)
        ];
    }

    public ObservableCollection<StaffConversation> Conversations { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · TƯƠNG ỨNG DANH SÁCH HỘI THOẠI";
}

public sealed class StaffProfileViewModel : ViewModelBase
{
    public StaffProfileViewModel()
    {
        Fields =
        [
            new("Họ và tên", "Nguyễn Hoàng Yến"),
            new("Email", "yen.nguyen@example.com"),
            new("Chức danh", "Quản lý dự án"),
            new("Doanh nghiệp", "Công ty GreenTech"),
            new("Trạng thái tài khoản", "Đang hoạt động")
        ];
    }

    public ObservableCollection<StaffProfileField> Fields { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · TƯƠNG ỨNG HỒ SƠ CÁ NHÂN";
}
