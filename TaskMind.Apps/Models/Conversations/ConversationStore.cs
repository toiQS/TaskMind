using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Conversations;

public static class ConversationStore
{
    public static readonly Guid CompanyAdminId = Guid.NewGuid();
    public static readonly Guid StaffYenId = Guid.NewGuid();
    public static readonly Guid StaffBaoId = Guid.NewGuid();
    public static readonly Guid StaffMaiId = Guid.NewGuid();
    public static readonly Guid StaffKhangId = Guid.NewGuid();
    public static readonly Guid StaffHanId = Guid.NewGuid();
    public static readonly Guid CandidateMinhAnhId = Guid.NewGuid();
    public static readonly Guid SchoolAdminId = Guid.NewGuid();
    public static readonly Guid SchoolThuHaId = Guid.NewGuid();
    public static readonly Guid TeacherMinhId = Guid.NewGuid();
    public static readonly Guid TeacherTranMinhId = Guid.NewGuid();
    public static readonly Guid StudentMinhAnhId = Guid.NewGuid();
    public static readonly Guid SchoolQuocLongId = Guid.NewGuid();

    public static ConversationMember CompanyAdmin { get; } =
        new(CompanyAdminId, "Quản trị viên doanh nghiệp", "Quản trị viên", "Nhân sự");

    public static ObservableCollection<Conversation> CompanyConversations { get; } =
    [
        new(Guid.NewGuid(), "Nhóm dự án GreenTech", "Dự án · GreenTech",
            [
                new(StaffBaoId, "Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", "10:10"),
                new(CompanyAdminId, "Quản trị viên doanh nghiệp", "Mình sẽ xem lại trong buổi sáng.", "10:18"),
                new(StaffMaiId, "Võ Ngọc Mai", "Mình đã kiểm tra và gửi lại kết quả.", "10:42")
            ],
            [
                CompanyAdmin,
                new(StaffYenId, "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"),
                new(StaffBaoId, "Phạm Quốc Bảo", "Thiết kế sản phẩm", "Nhân sự"),
                new(StaffMaiId, "Võ Ngọc Mai", "Kỹ sư phần mềm", "Nhân sự"),
                new(StaffKhangId, "Lê Minh Khang", "Quản lý dự án", "Nhân sự")
            ],
            unreadCount: 2),
        new(Guid.NewGuid(), "Trao đổi tuyển dụng", "Tuyển dụng · Product Designer",
            [
                new(StaffHanId, "Đặng Gia Hân", "Có 4 hồ sơ mới cho vị trí Product Designer.", "Hôm qua"),
                new(CompanyAdminId, "Quản trị viên doanh nghiệp", "Ứng viên đã xác nhận lịch phỏng vấn.", "Hôm qua")
            ],
            [
                CompanyAdmin,
                new(StaffYenId, "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"),
                new(StaffHanId, "Đặng Gia Hân", "Chuyên viên tuyển dụng", "Nhân sự"),
                new(CandidateMinhAnhId, "Nguyễn Minh Anh", "Ứng viên · Product Designer", "Ứng viên",
                    "Chờ phỏng vấn")
            ]),
        new(Guid.NewGuid(), "Nhóm quản lý nội bộ", "Doanh nghiệp · Nội bộ",
            [
                new(StaffYenId, "Nguyễn Hoàng Yến", "Mọi người cập nhật tiến độ trước cuộc họp nhé.", "Thứ 2"),
                new(CompanyAdminId, "Quản trị viên doanh nghiệp", "Cuộc họp tuần bắt đầu lúc 14:00.", "Thứ 2")
            ],
            [
                CompanyAdmin,
                new(StaffYenId, "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"),
                new(StaffKhangId, "Lê Minh Khang", "Kỹ sư phần mềm", "Nhân sự"),
                new(StaffHanId, "Đặng Gia Hân", "Chuyên viên tuyển dụng", "Nhân sự")
            ])
    ];

    public static ObservableCollection<Conversation> SchoolConversations { get; } =
    [
        new(Guid.NewGuid(), "Phòng Đào tạo", "Trao đổi nội bộ · 3 thành viên",
            [
                new(SchoolThuHaId, "Nguyễn Thu Hà", "Kế hoạch học kỳ mới đã được cập nhật.", "09:15"),
                new(SchoolAdminId, "Quản trị nhà trường", "Cảm ơn, tôi sẽ xem và phản hồi trong hôm nay.", "09:32")
            ],
            [
                new(TeacherMinhId, "Cô Minh", "Giảng viên", "Giảng viên", null, "Phụ trách lớp Lập trình .NET"),
                new(SchoolThuHaId, "Nguyễn Thu Hà", "Nhà trường", "Nhà trường", null, "Phòng Đào tạo"),
                new(TeacherTranMinhId, "Trần Minh", "Giảng viên", "Giảng viên", null, "Thành viên")
            ]),
        new(Guid.NewGuid(), "Giảng viên lớp .NET", "Lớp Lập trình .NET · 3 thành viên",
            [
                new(TeacherTranMinhId, "Trần Minh", "Tài liệu buổi học tiếp theo đã sẵn sàng.", "Hôm qua")
            ],
            [
                new(TeacherMinhId, "Cô Minh", "Giảng viên", "Giảng viên", null, "Phụ trách lớp"),
                new(TeacherTranMinhId, "Trần Minh", "Nhà trường", "Nhà trường", null, "Điều phối lớp"),
                new(StudentMinhAnhId, "Nguyễn Minh Anh", "Học viên", "Học viên", null, "HV001")
            ]),
        new(Guid.NewGuid(), "Thông báo nhà trường", "Trao đổi nhà trường · 2 thành viên",
            [
                new(SchoolQuocLongId, "Lê Quốc Long", "Cuộc họp chuyên môn bắt đầu lúc 14:00.", "Thứ 2")
            ],
            [
                new(TeacherMinhId, "Cô Minh", "Giảng viên", "Giảng viên", null, "Người nhận"),
                new(SchoolQuocLongId, "Lê Quốc Long", "Nhà trường", "Nhà trường", null, "Phòng Đào tạo")
            ])
    ];
}
