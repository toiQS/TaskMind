using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public static class ConversationStore
{
    public static ConversationMember CompanyAdmin { get; } =
        new("company-admin", "Quản trị viên doanh nghiệp", "Quản trị viên", "Nhân sự");

    public static ObservableCollection<Conversation> CompanyConversations { get; } =
    [
        new("CHAT-001", "Nhóm dự án GreenTech", "Dự án · GreenTech",
            [
                new("staff-bao", "Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", "10:10"),
                new("company-admin", "Quản trị viên doanh nghiệp", "Mình sẽ xem lại trong buổi sáng.", "10:18"),
                new("staff-mai", "Võ Ngọc Mai", "Mình đã kiểm tra và gửi lại kết quả.", "10:42")
            ],
            [
                CompanyAdmin,
                new("staff-yen", "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"),
                new("staff-bao", "Phạm Quốc Bảo", "Thiết kế sản phẩm", "Nhân sự"),
                new("staff-mai", "Võ Ngọc Mai", "Kỹ sư phần mềm", "Nhân sự"),
                new("staff-khang", "Lê Minh Khang", "Quản lý dự án", "Nhân sự")
            ],
            unreadCount: 2),
        new("CHAT-002", "Trao đổi tuyển dụng", "Tuyển dụng · Product Designer",
            [
                new("staff-han", "Đặng Gia Hân", "Có 4 hồ sơ mới cho vị trí Product Designer.", "Hôm qua"),
                new("company-admin", "Quản trị viên doanh nghiệp", "Ứng viên đã xác nhận lịch phỏng vấn.", "Hôm qua")
            ],
            [
                CompanyAdmin,
                new("staff-yen", "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"),
                new("staff-han", "Đặng Gia Hân", "Chuyên viên tuyển dụng", "Nhân sự"),
                new("candidate-minh-anh", "Nguyễn Minh Anh", "Ứng viên · Product Designer", "Ứng viên",
                    "Chờ phỏng vấn")
            ]),
        new("CHAT-003", "Nhóm quản lý nội bộ", "Doanh nghiệp · Nội bộ",
            [
                new("staff-yen", "Nguyễn Hoàng Yến", "Mọi người cập nhật tiến độ trước cuộc họp nhé.", "Thứ 2"),
                new("company-admin", "Quản trị viên doanh nghiệp", "Cuộc họp tuần bắt đầu lúc 14:00.", "Thứ 2")
            ],
            [
                CompanyAdmin,
                new("staff-yen", "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"),
                new("staff-khang", "Lê Minh Khang", "Kỹ sư phần mềm", "Nhân sự"),
                new("staff-han", "Đặng Gia Hân", "Chuyên viên tuyển dụng", "Nhân sự")
            ])
    ];

    public static ObservableCollection<Conversation> SchoolConversations { get; } =
    [
        new("CHAT-001", "Phòng Đào tạo", "Trao đổi nội bộ · 3 thành viên",
            [
                new("school-thu-ha", "Nguyễn Thu Hà", "Kế hoạch học kỳ mới đã được cập nhật.", "09:15"),
                new("school-admin", "Quản trị nhà trường", "Cảm ơn, tôi sẽ xem và phản hồi trong hôm nay.", "09:32")
            ],
            [
                new("teacher-minh", "Cô Minh", "Giảng viên", "Giảng viên", null, "Phụ trách lớp Lập trình .NET"),
                new("school-thu-ha", "Nguyễn Thu Hà", "Nhà trường", "Nhà trường", null, "Phòng Đào tạo"),
                new("teacher-tran-minh", "Trần Minh", "Giảng viên", "Giảng viên", null, "Thành viên")
            ]),
        new("CHAT-002", "Giảng viên lớp .NET", "Lớp Lập trình .NET · 3 thành viên",
            [
                new("teacher-tran-minh", "Trần Minh", "Tài liệu buổi học tiếp theo đã sẵn sàng.", "Hôm qua")
            ],
            [
                new("teacher-minh", "Cô Minh", "Giảng viên", "Giảng viên", null, "Phụ trách lớp"),
                new("teacher-tran-minh", "Trần Minh", "Nhà trường", "Nhà trường", null, "Điều phối lớp"),
                new("student-minh-anh", "Nguyễn Minh Anh", "Học viên", "Học viên", null, "HV001")
            ]),
        new("CHAT-003", "Thông báo nhà trường", "Trao đổi nhà trường · 2 thành viên",
            [
                new("school-quoc-long", "Lê Quốc Long", "Cuộc họp chuyên môn bắt đầu lúc 14:00.", "Thứ 2")
            ],
            [
                new("teacher-minh", "Cô Minh", "Giảng viên", "Giảng viên", null, "Người nhận"),
                new("school-quoc-long", "Lê Quốc Long", "Nhà trường", "Nhà trường", null, "Phòng Đào tạo")
            ])
    ];
}
