using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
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

public sealed class CompanyProjectsViewModel : CompanyWorkspaceViewModel
{
    public CompanyProjectsViewModel() : base(
        "Dự án",
        "Theo dõi tiến độ, thành viên và trạng thái các dự án của doanh nghiệp.",
        [
            new("Nền tảng học tập số", "Phát triển sản phẩm · 8 thành viên", "Đang thực hiện", "Cập nhật 45 phút trước", "D"),
            new("GreenTech", "Ứng dụng quản lý năng lượng · 6 thành viên", "Đang thực hiện", "Cập nhật 2 giờ trước", "G"),
            new("Cổng thông tin nội bộ", "Chuyển đổi số doanh nghiệp · 5 thành viên", "Sắp hoàn thành", "Hạn 18/12/2026", "C"),
            new("Ứng dụng chăm sóc khách hàng", "Nâng cấp trải nghiệm · 4 thành viên", "Tạm dừng", "Cập nhật hôm qua", "U")
        ])
    {
    }
}

public sealed class CompanyStaffViewModel : CompanyWorkspaceViewModel
{
    public CompanyStaffViewModel() : base(
        "Nhân sự",
        "Quản lý thành viên và lời mời tham gia tổ chức.",
        [
            new("Nguyễn Hoàng Yến", "Quản lý dự án · yen.nguyen@saomai.vn", "Đang hoạt động", "Tham gia 12/04/2025", "Y"),
            new("Lê Minh Khang", "Kỹ sư phần mềm · khang.le@saomai.vn", "Đang hoạt động", "Tham gia 03/06/2025", "K"),
            new("Phạm Quốc Bảo", "Thiết kế sản phẩm · bao.pham@saomai.vn", "Đang hoạt động", "Tham gia 19/08/2025", "B"),
            new("Đặng Gia Hân", "Chuyên viên tuyển dụng · han.dang@saomai.vn", "Chờ lời mời", "Đã gửi 01/12/2026", "H")
        ])
    {
    }
}

public sealed class CompanyRecruitmentViewModel : CompanyWorkspaceViewModel
{
    public CompanyRecruitmentViewModel() : base(
        "Tuyển dụng",
        "Theo dõi tin tuyển dụng và hồ sơ ứng viên của doanh nghiệp.",
        [
            new("Product Designer", "Toàn thời gian · TP. Hồ Chí Minh", "Đang mở", "12 hồ sơ · Đăng 20/11/2026", "P"),
            new("Backend Developer", "Toàn thời gian · Làm việc kết hợp", "Đang mở", "8 hồ sơ · Đăng 25/11/2026", "B"),
            new("Chuyên viên kiểm thử", "Toàn thời gian · Hà Nội", "Bản nháp", "Cập nhật 30/11/2026", "K"),
            new("Thực tập sinh Marketing", "Thực tập · TP. Hồ Chí Minh", "Đã đóng", "Đã nhận 24 hồ sơ", "M")
        ])
    {
    }
}

public sealed class CompanyContractsViewModel : CompanyWorkspaceViewModel
{
    public CompanyContractsViewModel() : base(
        "Hợp đồng",
        "Theo dõi hợp đồng trao đổi, trạng thái thực hiện và các yêu cầu cần xử lý.",
        [
            new("Hợp đồng GreenTech", "Dự án GreenTech · Đối tác: Sao Mai", "Chờ xác nhận", "Cập nhật 2 giờ trước", "G"),
            new("Hợp đồng nền tảng học tập", "Giai đoạn 2 · Đối tác: EduNext", "Đang thực hiện", "Bắt đầu 14/11/2026", "N"),
            new("Hợp đồng tư vấn sản phẩm", "Tư vấn trải nghiệm người dùng", "Hoàn thành", "Hoàn thành 27/11/2026", "T")
        ])
    {
    }
}

public abstract class CompanyWorkspaceViewModel : ViewModelBase
{
    protected CompanyWorkspaceViewModel(
        string title,
        string description,
        IEnumerable<CompanyWorkspaceEntry> entries)
    {
        Title = title;
        Description = description;
        Entries = new ObservableCollection<CompanyWorkspaceEntry>(entries);
    }

    public string Title { get; }
    public string Description { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public ObservableCollection<CompanyWorkspaceEntry> Entries { get; }
}

public sealed class CompanyConversationsViewModel : ViewModelBase
{
    private CompanyConversation _selectedConversation;

    public CompanyConversationsViewModel()
    {
        Conversations =
        [
            new("CHAT-001", "Nhóm dự án GreenTech", "Dự án · GreenTech",
                "Mình đã kiểm tra và gửi lại kết quả.", "10:42", 2,
                [
                    new("Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", "10:10", false),
                    new("Bạn", "Mình sẽ xem lại trong buổi sáng.", "10:18", true),
                    new("Võ Ngọc Mai", "Mình đã kiểm tra và gửi lại kết quả.", "10:42", false)
                ]),
            new("CHAT-002", "Trao đổi tuyển dụng", "Tuyển dụng · Product Designer",
                "Ứng viên đã xác nhận lịch phỏng vấn.", "Hôm qua", 0,
                [
                    new("Đặng Gia Hân", "Có 4 hồ sơ mới cho vị trí Product Designer.", "Hôm qua", false),
                    new("Bạn", "Ứng viên đã xác nhận lịch phỏng vấn.", "Hôm qua", true)
                ]),
            new("CHAT-003", "Nhóm quản lý nội bộ", "Doanh nghiệp · Nội bộ",
                "Cuộc họp tuần bắt đầu lúc 14:00.", "Thứ 2", 0,
                [
                    new("Nguyễn Hoàng Yến", "Mọi người cập nhật tiến độ trước cuộc họp nhé.", "Thứ 2", false),
                    new("Bạn", "Cuộc họp tuần bắt đầu lúc 14:00.", "Thứ 2", true)
                ])
        ];
        _selectedConversation = Conversations[0];
    }

    public ObservableCollection<CompanyConversation> Conversations { get; }

    public CompanyConversation SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetProperty(ref _selectedConversation, value);
        }
    }

    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}
