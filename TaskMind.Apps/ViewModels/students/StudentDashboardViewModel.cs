using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentDashboardViewModel : RoleDashboardViewModel
{
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly DispatcherTimer _registrationTimer;
    private StudentSectionMenuItem _selectedSection = null!;
    private ViewModelBase _currentSection = null!;

    public StudentDashboardViewModel() : base(
        "Học viên",
        "Theo dõi việc học, hoàn thành đánh giá và kết nối với cơ hội nghề nghiệp.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("Profile", "Thông tin cá nhân", "HS"),
            new("Courses", "Môn học", "M"),
            new("Results", "Kết quả đánh giá", "KQ"),
            new("Projects", "Dự án", "DA"),
            new("Exams", "Kiểm tra", "KT"),
            new("Registration", "Đăng ký môn học", "ĐK"),
            new("Schedule", "Thời khóa biểu", "TKB"),
            new("Conversations", "Hội thoại", "H"),
            new("Recruitment", "Tra cứu tuyển dụng", "TD")
        ];
        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
        _registrationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _registrationTimer.Tick += (_, _) => RefreshRegistrationAvailability();
        _registrationTimer.Start();
    }

    public ObservableCollection<StudentSectionMenuItem> Sections { get; }

    public StudentSectionMenuItem SelectedSection
    {
        get => _selectedSection;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedSection, value))
                CurrentSection = CreateSection(value.Key);
        }
    }

    public ViewModelBase CurrentSection
    {
        get => _currentSection;
        private set => SetProperty(ref _currentSection, value);
    }

    private ViewModelBase CreateSection(string key)
    {
        if (_sectionCache.TryGetValue(key, out var cached))
            return cached;

        ViewModelBase section = key switch
        {
            "Overview" => CreateOverviewSection(),
            "Profile" => CreateProfileSection(),
            "Courses" => CreateCoursesSection(),
            "Results" => CreateResultsSection(),
            "Projects" => new StudentProjectsViewModel(),
            "Exams" => CreateExamsSection(),
            "Registration" => CreateRegistrationSection(),
            "Schedule" => CreateScheduleSection(),
            "Conversations" => new StudentSectionViewModel(
                "Hội thoại",
                "Trao đổi với giảng viên, nhà trường và thành viên trong nhóm dự án.",
                isConversation: true,
                dataNotice: "Đang tải hội thoại từ API..."),
            "Recruitment" => new StudentSectionViewModel(
                "Tra cứu tuyển dụng",
                "Cơ hội thực tập và việc làm được đăng từ quản trị doanh nghiệp.",
                isRecruitment: true,
                dataNotice: "Đang tải tin tuyển dụng từ API..."),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục học viên không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }

    private StudentSectionViewModel CreateExamsSection()
    {
        var section = new StudentSectionViewModel(
            "Kiểm tra",
            "Danh sách bài kiểm tra khả dụng được tải từ API.",
            dataNotice: "Đang tải bài kiểm tra từ API...");
        _ = section.LoadAvailableAssessmentsAsync();
        return section;
    }

    private static StudentSectionViewModel CreateProfileSection()
    {
        var section = new StudentSectionViewModel(
            "Thông tin cá nhân học viên",
            "Thông tin cá nhân do API hồ sơ trả về.",
            dataNotice: "Đang tải hồ sơ từ API...");
        _ = section.LoadProfileAsync();
        return section;
    }

    private static StudentSectionViewModel CreateResultsSection()
    {
        var section = new StudentSectionViewModel(
            "Kết quả đánh giá",
            "Bài nộp và kết quả đánh giá của tài khoản hiện tại.",
            dataNotice: "Đang tải kết quả từ API...");
        _ = section.LoadAssessmentResultsAsync();
        return section;
    }

    private static StudentSectionViewModel CreateOverviewSection()
    {
        var section = new StudentSectionViewModel(
            "Tổng quan học tập",
            "Tổng hợp chỉ số, hoạt động và lối tắt do API cung cấp.",
            dataNotice: "Đang tải tổng quan từ API...");
        _ = section.LoadDashboardAsync("Student");
        return section;
    }

    private static StudentSectionViewModel CreateCoursesSection()
    {
        var groups = new[]
        {
            new StudentCourseGroup(
                "Đã học và đạt",
                [
                    new("Cơ sở lập trình", "Giảng viên: Cô Lan · 3 tín chỉ", "Đã đạt", "Điểm: 8.6/10"),
                    new("Kỹ năng làm việc nhóm", "Giảng viên: Thầy Nam · 2 tín chỉ", "Đã đạt", "Điểm: 9.0/10"),
                    new("Tin học đại cương", "Giảng viên: Cô Hoa · 3 tín chỉ", "Đã đạt", "Điểm: 7.8/10")
                ]),
            new StudentCourseGroup(
                "Đang học",
                [
                    new("Cơ sở dữ liệu", "Giảng viên: Cô Lan · 4 tín chỉ", "Đang học", "Tuần 6/12"),
                    new("Lập trình .NET", "Giảng viên: Cô Minh · 3 tín chỉ", "Đang học", "Tuần 8/12"),
                    new("Thiết kế UI/UX", "Giảng viên: Thầy Trần Minh · 3 tín chỉ", "Đang học", "Tuần 7/12"),
                    new("Toán rời rạc", "Giảng viên: Thầy Phúc · 3 tín chỉ", "Đang học", "Tuần 4/10")
                ]),
            new StudentCourseGroup(
                "Chưa học",
                [
                    new("Phát triển ứng dụng di động", "3 tín chỉ · Học kỳ II", "Chưa học", "Chưa đăng ký"),
                    new("Trí tuệ nhân tạo", "4 tín chỉ · Học kỳ II", "Chưa học", "Chưa bắt đầu"),
                    new("Đồ án chuyên ngành", "5 tín chỉ · Học kỳ II", "Chưa học", "Chưa bắt đầu")
                ]),
            new StudentCourseGroup(
                "Đã học nhưng chưa đạt",
                [
                    new("Xác suất thống kê", "Giảng viên: Thầy Hùng · 3 tín chỉ", "Đã học · chưa đạt", "Điểm: 4.5/10 · Cần học lại"),
                    new("Nhập môn kinh tế", "Giảng viên: Cô Mai · 2 tín chỉ", "Đã học · chưa đạt", "Điểm: 4.0/10 · Cần học lại")
                ])
        };
        var allCourses = groups.SelectMany(group => group.Courses).ToArray();

        return new StudentSectionViewModel(
            "Môn học",
            "Môn học được phân loại theo kết quả và tiến độ để dễ theo dõi, sắp xếp theo tên trong từng nhóm.",
            [
                new("Tổng số môn", allCourses.Length.ToString(), "Đã phân loại theo trạng thái", "M"),
                new("Đang học", groups[1].CourseCount.ToString(), "Trong học kỳ hiện tại", "ĐH"),
                new("Đã học và đạt", groups[0].CourseCount.ToString(), "Đã có kết quả đạt", "✓"),
                new("Cần học lại", groups[3].CourseCount.ToString(), "Đã học nhưng chưa đạt", "!")
            ],
            isCourses: true,
            courseGroups: groups,
            dataNotice: "DỮ LIỆU HỌC TẬP MINH HỌA · KẾT QUẢ VÀ MÔN HỌC CHƯA ĐỒNG BỘ TỪ NHÀ TRƯỜNG");
    }

    private StudentSectionViewModel CreateProjectsSection()
    {
        var projects = new[]
        {
            new StudentProject(
                Guid.NewGuid(),
                "Ứng dụng quản lý lớp học",
                "Xây dựng nền tảng hỗ trợ giảng viên và học viên quản lý hoạt động học tập.",
                "Đồ án môn Lập trình .NET",
                "Trưởng nhóm · Lập trình giao diện",
                "Đang thực hiện",
                "Cập nhật hôm nay",
                [
                    new("Nguyễn Minh Anh", "Trưởng nhóm · Lập trình giao diện", "MA"),
                    new("Trần Quốc Bảo", "Lập trình Backend", "QB"),
                    new("Võ Ngọc Mai", "Thiết kế sản phẩm", "NM")
                ],
                [
                    new("Phân tích yêu cầu", "Hoàn thành 25/11",
                    [
                        new("Thống nhất yêu cầu nghiệp vụ", true),
                        new("Phác thảo luồng người dùng", true)
                    ]),
                    new("Phát triển tính năng", "Hạn 12/12/2026",
                    [
                        new("Xây dựng màn hình quản lý lớp", true),
                        new("Tích hợp danh sách học viên", false),
                        new("Hoàn thiện giao diện lịch học", false)
                    ]),
                    new("Báo cáo và nghiệm thu", "Hạn 18/12/2026",
                    [
                        new("Viết báo cáo đồ án", false),
                        new("Chuẩn bị thuyết trình", false)
                    ])
                ]),
            new StudentProject(
                Guid.NewGuid(),
                "GreenTech - Giải pháp năng lượng xanh",
                "Dự án liên môn về theo dõi mức tiêu thụ năng lượng và đề xuất giải pháp tiết kiệm.",
                "Dự án liên môn · Nhà trường",
                "Thành viên · Phân tích dữ liệu",
                "Đang thực hiện",
                "Cập nhật hôm qua",
                [
                    new("Nguyễn Minh Anh", "Phân tích dữ liệu", "MA"),
                    new("Phạm Quốc Bảo", "Trưởng nhóm", "QB"),
                    new("Lê Thu Hà", "Nghiên cứu", "TH")
                ],
                [
                    new("Khảo sát dữ liệu", "Hoàn thành 28/11",
                    [
                        new("Thu thập dữ liệu sử dụng điện", true),
                        new("Tổng hợp yêu cầu đề tài", true)
                    ]),
                    new("Phân tích và đề xuất", "Hạn 15/12/2026",
                    [
                        new("Phân loại dữ liệu tiêu thụ", true),
                        new("Xây dựng đề xuất tiết kiệm", false),
                        new("Chuẩn bị báo cáo nhóm", false)
                    ])
                ])
        };
        var items = projects.Select(project => new StudentSectionItem(
            project.Title,
            $"{project.CourseName} · {project.Role}",
            project.Status,
            $"{project.ProgressPercent}% · {project.UpdatedAt}",
            "Xem chi tiết",
            true,
            actionParameter: project));
        return new StudentSectionViewModel(
            "Dự án học tập",
            "Theo dõi thông tin dự án, thành viên, các giai đoạn và nhiệm vụ được giao trong học tập ở nhà trường.",
            [
                new("Dự án đang tham gia", projects.Length.ToString(), "Môn học và dự án liên môn", "DA"),
                new("Nhiệm vụ hoàn thành", projects.SelectMany(project => project.Milestones).SelectMany(milestone => milestone.Tasks).Count(task => task.IsCompleted).ToString(), "Được cập nhật theo từng giai đoạn", "✓")
            ],
            items,
            itemAction: item =>
            {
                if (item.ActionParameter is StudentProject project &&
                    _sectionCache.TryGetValue("Projects", out var section) &&
                    section is StudentSectionViewModel studentSection)
                    studentSection.OpenProjectDetails(project);
            },
            dataNotice: "DỮ LIỆU MINH HỌA · DỰ ÁN THUỘC MÔN HỌC/HOẠT ĐỘNG NHÀ TRƯỜNG · KHÔNG CÓ MÔI TRƯỜNG DEV/TEST/PRODUCTION");
    }

    private StudentSectionViewModel CreateRegistrationSection()
    {
        return new StudentSectionViewModel(
            "Đăng ký môn học",
            "Môn học mở đăng ký chưa thể tải vì API yêu cầu mã trường; tài khoản hiện tại không cung cấp mã này.",
            isRegistration: true,
            dataNotice: "API có POST đăng ký theo offeringId nhưng không có endpoint lấy offerings dành cho học viên hiện tại.");
    }

    private StudentSectionViewModel CreateScheduleSection()
    {
        var section = new StudentSectionViewModel(
            "Thời khóa biểu",
            "Lịch học và lịch kiểm tra theo tuần.",
            isSchedule: true,
            dataNotice: "Đang tải thời khóa biểu từ API...");
        var today = DateTime.Today;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        section.SetWeek(monday);
        return section;
    }

    private void RefreshRegistrationAvailability()
    {
        if (!_sectionCache.TryGetValue("Registration", out var cached) ||
            cached is not StudentSectionViewModel section)
            return;

        foreach (var item in section.Items)
        {
            if (item.ActionAvailableAt is not { } availableAt || item.Status == "Đã đăng ký")
                continue;

            var isOpen = DateTimeOffset.Now >= availableAt;
            item.IsActionEnabled = isOpen;
            item.ActionText = isOpen ? "Đăng ký môn" : "Chưa mở";
            item.Status = isOpen ? "Đang mở" : $"Mở lúc {availableAt:dd/MM HH:mm}";
        }
    }
}
