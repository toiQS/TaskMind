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
            "Overview" => new StudentSectionViewModel(
                "Tổng quan học tập",
                "Tổng hợp môn học, kết quả, lịch sắp tới và các việc cần hoàn thành.",
                [
                    new("Môn học đang theo học", "4", "Trong học kỳ hiện tại", "M"),
                    new("Bài kiểm tra", "2", "Có bài sắp đến hạn", "KT"),
                    new("Dự án đang tham gia", "2", "1 nhiệm vụ cần cập nhật", "DA"),
                    new("Điểm trung bình", "8.4", "Kết quả học kỳ", "★")
                ],
                [
                    new("Kiểm tra C# cơ bản", "Lớp Lập trình .NET", "Sắp đến hạn", "Ngày mai"),
                    new("Đăng ký học kỳ mới", "Đợt đăng ký do nhà trường thông báo", "Đang mở", "Đến 15/12"),
                    new("Dự án GreenTech", "Nhóm đã giao nhiệm vụ mới", "Cập nhật mới", "35 phút trước")
                ]),
            "Profile" => new StudentSectionViewModel(
                "Thông tin cá nhân học viên",
                "Thông tin hồ sơ học tập được nhà trường xác nhận.",
                [
                    new("Mã học viên", "HV001", "Hồ sơ đang hoạt động", "ID"),
                    new("Lớp", "CNTT-K26A", "Năm học 2026–2027", "L"),
                    new("Cố vấn học tập", "Cô Minh", "Khoa Công nghệ thông tin", "GV")
                ],
                [
                    new("Họ và tên", "Nguyễn Minh Anh", "Đã xác minh", "Cá nhân"),
                    new("Email", StudentProjectsViewModel.PreviewStudentEmail, "Đã xác minh", "Liên hệ"),
                    new("Trường", "Trường Công nghệ TaskMind", "Đang theo học", "Tổ chức"),
                    new("Ngày nhập học", "05/09/2026", "Năm học 2026–2027", "Học tập")
                ]),
            "Courses" => CreateCoursesSection(),
            "Results" => new StudentSectionViewModel(
                "Kết quả đánh giá",
                "Kết quả học tập do giảng viên và nhà trường ghi nhận.",
                [
                    new("Điểm trung bình", "8.4", "Trên thang điểm 10", "★"),
                    new("Kết quả từ giảng viên", "8", "Bài đánh giá đã chấm", "GV"),
                    new("Kết quả từ nhà trường", "3", "Đánh giá học kỳ", "NT")
                ],
                [
                    new("Kiểm tra C# cơ bản", "Giảng viên: Cô Minh · Lập trình .NET", "Đã chấm", "8.7/10"),
                    new("Thiết kế wireframe", "Giảng viên: Thầy Trần Minh · UI/UX", "Đã chấm", "9.0/10"),
                    new("Đánh giá giữa kỳ", "Nhà trường · Học kỳ I", "Đã xác nhận", "8.2/10"),
                    new("Năng lực học tập", "Nhà trường · Cố vấn học tập", "Đạt", "Tốt")
                ]),
            "Projects" => new StudentProjectsViewModel(),
            "Exams" => CreateExamsSection(),
            "Registration" => CreateRegistrationSection(),
            "Schedule" => CreateScheduleSection(),
            "Conversations" => new StudentSectionViewModel(
                "Hội thoại",
                "Trao đổi với giảng viên, nhà trường và thành viên trong nhóm dự án.",
                [
                    new("Cuộc trò chuyện", "3", "Giảng viên, nhà trường, nhóm", "H"),
                    new("Tin chưa đọc", "2", "Cần phản hồi", "!")
                ],
                isConversation: true,
                conversations:
                [
                    new("Giảng viên lớp .NET", "Lớp Lập trình .NET · Học kỳ I",
                        ["Cô Minh · Giảng viên", "Nguyễn Minh Anh · Học viên", "Trần Quốc Bảo · Học viên"],
                        [
                            new("Cô Minh", "Tài liệu buổi học tiếp theo đã sẵn sàng.", DateTime.Today.AddHours(9)),
                            new("Bạn", "Em cảm ơn cô, em sẽ xem trước tài liệu ạ.", DateTime.Today.AddHours(9).AddMinutes(12))
                        ]),
                    new("Nhóm dự án GreenTech", "Dự án học tập · GreenTech",
                        ["Nguyễn Minh Anh · Học viên", "Phạm Quốc Bảo · Học viên", "Võ Ngọc Mai · Học viên"],
                        [
                            new("Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", DateTime.Today.AddHours(10)),
                            new("Bạn", "Mình sẽ xem lại trong hôm nay.", DateTime.Today.AddHours(10).AddMinutes(15))
                        ]),
                    new("Phòng Đào tạo", "Thông báo nhà trường",
                        ["Phòng Đào tạo · Nhà trường", "Nguyễn Minh Anh · Học viên"],
                        [new("Phòng Đào tạo", "Kế hoạch học kỳ mới đã được cập nhật.", DateTime.Today.AddDays(-1).AddHours(15))])
                ]),
            "Recruitment" => new StudentSectionViewModel(
                "Tra cứu tuyển dụng",
                "Cơ hội thực tập và việc làm được đăng từ quản trị doanh nghiệp.",
                [
                    new("Vị trí phù hợp", "6", "Theo kỹ năng và hồ sơ", "TD"),
                    new("Hạn nộp sắp tới", "2", "Trong 7 ngày", "!")
                ],
                jobs:
                [
                    new("Thực tập sinh .NET", "GreenTech", "Khoa Công nghệ thông tin", "Phát triển phần mềm", "Thực tập", "TP. Hồ Chí Minh",
                        "Tham gia phát triển API và các chức năng cho nền tảng quản lý năng lượng.",
                        "Đang theo học ngành CNTT; biết C# cơ bản; có thể thực tập tối thiểu 3 tháng.", "12/12/2026"),
                    new("Junior UI/UX Designer", "TaskMind Studio", "Khoa Công nghệ thông tin", "Thiết kế số", "Bán thời gian", "Từ xa",
                        "Thiết kế luồng trải nghiệm, wireframe và prototype cho sản phẩm giáo dục.",
                        "Có portfolio UI/UX; sử dụng Figma; hiểu nguyên tắc thiết kế responsive.", "18/12/2026"),
                    new("Data Analyst Intern", "Công ty Dữ liệu Việt", "Khoa Kinh tế", "Phân tích dữ liệu", "Thực tập", "TP. Hồ Chí Minh",
                        "Hỗ trợ làm sạch dữ liệu và tạo báo cáo phân tích.",
                        "Biết SQL căn bản và Excel; ưu tiên có kiến thức thống kê.", "22/12/2026"),
                    new("AI Research Trainee", "TaskMind Labs", "Khoa Công nghệ thông tin", "Trí tuệ nhân tạo", "Toàn thời gian", "Hà Nội",
                        "Hỗ trợ nghiên cứu và đánh giá mô hình học máy.",
                        "Đã học Python và xác suất thống kê; điểm trung bình từ 8.0.", "28/12/2026", isEligible: false)
                ],
                isRecruitment: true),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục học viên không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }

    private StudentSectionViewModel CreateExamsSection()
    {
        var codeExam = new StudentExam(
            "Bài kiểm tra C# cơ bản",
            "Lập trình .NET · Cô Minh",
            "Ngày mai, 23:59",
            45,
            [
                new("Trong C#, kiểu int là kiểu dữ liệu giá trị.", StudentExamQuestionType.TrueFalse, ["Đúng", "Sai"]),
                new("Giải thích sự khác nhau giữa interface và abstract class.", StudentExamQuestionType.Essay),
                new("Cài đặt hàm kiểm tra chuỗi palindrome. Có thể nộp câu trả lời hoặc tải tệp mã nguồn.", StudentExamQuestionType.Code)
            ]);
        var essayExam = new StudentExam(
            "Phân tích trải nghiệm người dùng",
            "Thiết kế UI/UX · Thầy Trần Minh",
            "15/12/2026, 17:00",
            30,
            [
                new("Nêu ba nguyên tắc cần ưu tiên khi thiết kế biểu mẫu đăng ký trên thiết bị di động.", StudentExamQuestionType.Essay)
            ]);
        return new StudentSectionViewModel(
            "Kiểm tra",
            "Nhận bài kiểm tra từ giảng viên, làm bài và nộp câu trả lời hoặc tệp mã nguồn trong cửa sổ riêng.",
            [
                new("Chưa làm", "2", "Có hạn nộp trong tuần", "KT"),
                new("Đã nộp", "8", "Đang chờ hoặc đã có kết quả", "N")
            ],
            [
                new(codeExam.Title, $"{codeExam.CourseName} · Đúng/Sai, tự luận và mã nguồn · {codeExam.DurationMinutes} phút",
                    codeExam.Status, codeExam.DueAt, "Mở bài kiểm tra", true, actionParameter: codeExam),
                new(essayExam.Title, $"{essayExam.CourseName} · Tự luận · {essayExam.DurationMinutes} phút",
                    essayExam.Status, essayExam.DueAt, "Mở bài kiểm tra", true, actionParameter: essayExam)
            ],
            itemAction: item =>
            {
                if (item.ActionParameter is StudentExam exam && exam.Status != "Đã nộp" &&
                    _sectionCache.TryGetValue("Exams", out var section) &&
                    section is StudentSectionViewModel studentSection)
                    studentSection.OpenExam(exam);
            },
            dataNotice: "BÀI KIỂM TRA ĐƯỢC GIAO BỞI GIẢNG VIÊN · BÀI LÀM CHỈ ĐƯỢC GHI NHẬN TRONG BẢN XEM TRƯỚC");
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
        var opensLater = DateTimeOffset.Now.AddDays(3);
        var items = new[]
        {
            new StudentSectionItem(
                "Phân tích dữ liệu",
                "Khoa Kinh tế · Phân tích dữ liệu · 3 tín chỉ · Cô Lan",
                "Đang mở",
                $"Nhận đăng ký đến {DateTimeOffset.Now.AddDays(7):dd/MM}",
                "Đăng ký môn",
                true,
                department: "Khoa Kinh tế",
                major: "Phân tích dữ liệu"),
            new StudentSectionItem(
                "Lập trình ứng dụng di động",
                "Khoa CNTT · Phát triển phần mềm · 3 tín chỉ · Thầy Nam",
                "Đang mở",
                $"Nhận đăng ký đến {DateTimeOffset.Now.AddDays(7):dd/MM}",
                "Đăng ký môn",
                true,
                department: "Khoa Công nghệ thông tin",
                major: "Phát triển phần mềm"),
            new StudentSectionItem(
                "Trí tuệ nhân tạo",
                "Khoa CNTT · Trí tuệ nhân tạo · 4 tín chỉ · Giảng viên sẽ được thông báo",
                $"Mở lúc {opensLater:dd/MM HH:mm}",
                "Chưa đến thời hạn",
                "Chưa mở",
                false,
                opensLater,
                department: "Khoa Công nghệ thông tin",
                major: "Trí tuệ nhân tạo")
        };
        var section = new StudentSectionViewModel(
            "Đăng ký môn học",
            "Lọc theo phòng ban, chuyên ngành hoặc tìm tên môn học. Chỉ đăng ký được trong thời gian nhà trường mở.",
            [
                new("Môn đang mở", "2", "Có thể đăng ký ngay", "ĐK"),
                new("Môn sắp mở", "1", "Tự kích hoạt đúng thời hạn", "⏱")
            ],
            items,
            isRegistration: true,
            itemAction: item =>
            {
                if (item.ActionAvailableAt is { } availableAt && DateTimeOffset.Now < availableAt)
                {
                    item.Status = $"Chỉ mở lúc {availableAt:dd/MM HH:mm}";
                    return;
                }

                if (!item.IsActionEnabled)
                    return;
                item.Status = "Đã đăng ký";
                item.ActionText = "Đã đăng ký";
                item.IsActionEnabled = false;
            },
            dataNotice: "DANH SÁCH VÀ THỜI HẠN DO NHÀ TRƯỜNG CÔNG BỐ · BẢN XEM TRƯỚC");
        return section;
    }

    private StudentSectionViewModel CreateScheduleSection()
    {
        var section = new StudentSectionViewModel(
            "Thời khóa biểu",
            "Lịch học và lịch kiểm tra theo tuần.",
            isSchedule: true);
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
