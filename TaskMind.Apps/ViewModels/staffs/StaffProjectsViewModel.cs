using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Net.NetworkInformation;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffProjectsViewModel : ViewModelBase
{
    
    public StaffProjectsViewModel(StaffUserContext? currentUser = null)
    {
        CurrentUser = currentUser ?? new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Quản lý dự án",
            StaffPositionLevel.Manager,
            "Công ty GreenTech");
        Projects =
        [
            new(Guid.Parse("7d65f32f-24b9-4c70-9ec8-0ee7c9f649e1"), "Nền tảng GreenTech", "Phát triển giải pháp quản lý năng lượng xanh.",
                "Quản lý dự án", "Đang thực hiện", "Cập nhật 12 phút trước", 68,
                [
                    new("Nguyễn Hoàng Yến", "Quản lý dự án", "Y"),
                    new("Lê Minh Khang", "Kỹ sư phần mềm", "K"),
                    new("Phạm Quốc Bảo", "Thiết kế sản phẩm", "B")
                ],
                [
                    new("Khảo sát & phạm vi", "28/11/2026",
                    [
                        new(Guid.NewGuid(), "Thu thập phạm vi nghiệp vụ", 5, true, "Nguyễn Hoàng Yến"),
                        new(Guid.NewGuid(), "Chốt tiêu chí nghiệm thu", 5, true, "Nguyễn Hoàng Yến"),
                        new(Guid.NewGuid(), "Lập kế hoạch triển khai", 5, true, "Nguyễn Hoàng Yến")
                    ]),
                    new("Phát triển tính năng", "Cập nhật hôm nay",
                    [
                        new(Guid.NewGuid(), "Xây dựng API theo dõi năng lượng", 10, true, "Lê Minh Khang"),
                        new(Guid.NewGuid(), "Thiết kế dashboard tiêu thụ", 8, true, "Phạm Quốc Bảo"),
                        new(Guid.NewGuid(), "Cảnh báo khi vượt ngưỡng", 4, false, "Lê Minh Khang"),
                        new(Guid.NewGuid(), "Tích hợp biểu đồ dữ liệu", 3, false, "Phạm Quốc Bảo")
                    ]),
                    new("Kiểm thử tích hợp", "Dự kiến 08/12/2026",
                    [
                        new(Guid.NewGuid(), "Kiểm thử tải dữ liệu", 1, true, "Võ Ngọc Mai"),
                        new(Guid.NewGuid(), "Kiểm thử phân quyền", 4, false, "Võ Ngọc Mai")
                    ]),
                    new("Phát hành", "Dự kiến 15/12/2026",
                    [
                        new(Guid.NewGuid(), "Chuẩn bị môi trường sản phẩm", 2, false, "Nguyễn Hoàng Yến"),
                        new(Guid.NewGuid(), "Theo dõi sau phát hành", 3, false, "Nguyễn Hoàng Yến")
                    ])
                ],
                CreateEnvironments("greentech")),
            new(Guid.Parse("9a0be80b-f66a-4a7c-80a3-fce71d6e4bc1"), "Ứng dụng quản lý lớp học", "Xây dựng công cụ phối hợp cho lớp học.",
                "Thành viên · Kỹ sư phần mềm", "Đang thực hiện", "Cập nhật hôm qua", 42,
                [
                    new("Trần Minh Phúc", "Quản lý dự án", "P"),
                    new("Nguyễn Hoàng Yến", "Kỹ sư phần mềm", "Y")
                ],
                [
                    new("Phân tích yêu cầu", "25/11/2026",
                    [
                        new(Guid.NewGuid(), "Hoàn thiện luồng nghiệp vụ lớp học", 5, true, "Trần Minh Phúc")
                    ]),
                    new("Phát triển ứng dụng", "Cập nhật hôm qua",
                    [
                        new(Guid.NewGuid(), "Xây dựng màn hình quản lý lớp", 8, true, "Nguyễn Hoàng Yến"),
                        new(Guid.NewGuid(), "Tạo chức năng điểm danh", 8, true, "Trần Minh Phúc"),
                        new(Guid.NewGuid(), "Kết nối thông báo", 10, false, "Nguyễn Hoàng Yến"),
                        new(Guid.NewGuid(), "Phân quyền giáo viên", 8, false, "Trần Minh Phúc"),
                        new(Guid.NewGuid(), "Xuất báo cáo lớp", 6, false, "Nguyễn Hoàng Yến")
                    ]),
                    new("Kiểm thử người dùng", "Dự kiến 12/12/2026",
                    [
                        new(Guid.NewGuid(), "Kiểm thử trải nghiệm trên thiết bị di động", 5, false, "Nguyễn Hoàng Yến")
                    ])
                ],
                CreateEnvironments("classroom")),
            new(Guid.Parse("f6bbcd48-a92c-4882-9b82-084751025c1f"), "Cổng thông tin nội bộ", "Tối ưu trải nghiệm và luồng thông tin nhân sự.",
                "Cộng tác viên", "Đang chờ", "Cập nhật 2 ngày trước", 15,
                [
                    new("Đặng Gia Hân", "Quản lý sản phẩm", "H"),
                    new("Nguyễn Hoàng Yến", "Cộng tác viên", "Y")
                ],
                [
                    new("Khởi tạo dự án", "Cập nhật 2 ngày trước",
                    [
                        new(Guid.NewGuid(), "Thống nhất mục tiêu dự án", 3, true, "Đặng Gia Hân"),
                        new(Guid.NewGuid(), "Lập danh sách yêu cầu còn lại", 10, false, "Đặng Gia Hân"),
                        new(Guid.NewGuid(), "Xác định nhóm người dùng", 5, false, "Nguyễn Hoàng Yến")
                    ]),
                    new("Thiết kế trải nghiệm", "Chưa lên lịch",
                    [
                        new(Guid.NewGuid(), "Thiết kế luồng tra cứu thông tin", 1, false, "Đặng Gia Hân")
                    ]),
                    new("Triển khai", "Chưa lên lịch",
                    [
                        new(Guid.NewGuid(), "Xây dựng trang thông tin nội bộ", 1, false, "Nguyễn Hoàng Yến")
                    ])
                ],
                CreateEnvironments("portal")),
            new(Guid.Parse("bca76b6d-bcf6-4b79-9c2c-9a7a48bf21d8"), "Nền tảng phân tích dữ liệu", "Xây dựng nền tảng phân tích dữ liệu vận hành cho công ty.",
                "Thành viên · Kỹ sư phần mềm", "Mới tham gia", "Vừa được thêm vào dự án", 0,
                [
                    new(CurrentUser.Name, "Kỹ sư phần mềm", GetInitial(CurrentUser.Name)),
                    new("Lê Minh Khang", "Quản lý dự án", "K")
                ],
                [],
                CreateUnclonedEnvironments(),
                IsSourceCloned: false)
        ];
        Projects.Clear();
        OpenProjectCommand = new RelayCommand(OpenProject);
        _ = LoadAsync();
    }

    public ObservableCollection<StaffProject> Projects { get; }
    public StaffUserContext CurrentUser { get; }
    private string _dataNotice = "Đang tải dự án từ API...";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
    public RelayCommand OpenProjectCommand { get; }

    public event Action<StaffProject, StaffUserContext>? ProjectOpenRequested;

    private void OpenProject(object? parameter)
    {
        if (parameter is not StaffProject project || !Projects.Contains(project))
            throw new ArgumentException("Dự án cần mở không hợp lệ.", nameof(parameter));
        ProjectOpenRequested?.Invoke(project, CurrentUser);
    }

    public void UpdateProject(StaffProject updatedProject)
    {
        ArgumentNullException.ThrowIfNull(updatedProject);
        var existingProject = Projects.FirstOrDefault(project => project.Id == updatedProject.Id);
        if (existingProject is null)
            throw new InvalidOperationException($"Không tìm thấy dự án {updatedProject.Id}.");

        Projects[Projects.IndexOf(existingProject)] = updatedProject;
    }

    private async Task LoadAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<ProjectPage>("projects?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Projects.Clear();
            foreach (var project in response.Data.Items)
            {
                Projects.Add(new StaffProject(
                    project.Id,
                    project.Name,
                    project.Description,
                    "Thành viên",
                    MapStatus(project.Status),
                    project.UpdatedAt.ToLocalTime().ToString("g"),
                    0,
                    [],
                    [],
                    CreateUnclonedEnvironments()));
            }
            DataNotice = "Dự án được tải từ API; danh sách chưa trả thành viên, tiến độ, mốc công việc hoặc môi trường. Tệp nguồn tiếp tục dùng thao tác cục bộ.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải dự án đã hết thời gian chờ.";
        }
    }

    private static string MapStatus(string status) => status switch
    {
        "InProgress" => "Đang thực hiện",
        "Paused" => "Tạm dừng",
        "Completed" => "Hoàn thành",
        "Cancelled" => "Đã hủy",
        _ => status
    };

    public sealed record ProjectPage(
        IReadOnlyList<ProjectResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ProjectResponse(
        Guid Id, string Name, string Description, string Status, string OwnerName, DateTimeOffset UpdatedAt);

    private static IReadOnlyList<StaffProjectEnvironment> CreateEnvironments(string projectKey) =>
    [
        new("dev", "Môi trường Dev", GetSourcePath(projectKey, "dev"),
            [
                new($"src/{projectKey}/ProjectOverviewViewModel.cs", "M", 8, 2,
                [
                    new("context", "24", "24", "public sealed class ProjectOverviewViewModel"),
                    new("deletion", "25", "", "    private string _status = \"Draft\";"),
                    new("addition", "", "25", "    private string _status = \"InProgress\";"),
                    new("context", "26", "26", "    public string Status => _status;"),
                    new("addition", "", "27", "    public int ProgressPercent => 68;"),
                    new("addition", "", "28", "    public string UpdatedAt => \"12 phút trước\";")
                ])
            ],
            [
                new("Lê Minh Khang", "Cập nhật luồng xử lý dự án", "10:42 hôm nay", 2),
                new("Phạm Quốc Bảo", "Thêm giao diện thành viên", "Hôm qua, 16:20", 1)
            ],
            [
                "[10:42:18] [INFO] Dev workspace khởi động.",
                "[10:42:21] [INFO] Đã tải cấu hình phát triển.",
                "[10:43:02] [INFO] Hot reload hoàn tất."
            ]),
        new("test", "Môi trường Test", GetSourcePath(projectKey, "test"),
            [
                new($"tests/{projectKey}/ProjectWorkflowTests.cs", "A", 6, 0,
                [
                    new("addition", "", "1", "public sealed class ProjectWorkflowTests"),
                    new("addition", "", "2", "{"),
                    new("addition", "", "3", "    [TestMethod]"),
                    new("addition", "", "4", "    public void ProjectProgress_IsWithinRange()"),
                    new("addition", "", "5", "    {"),
                    new("addition", "", "6", "        Assert.IsTrue(progress is >= 0 and <= 100);")
                ])
            ],
            [
                new("CI Runner", "Bắt đầu bộ kiểm thử tích hợp", "10:35 hôm nay", 1),
                new("CI Runner", "24 kiểm thử thành công, 0 thất bại", "10:38 hôm nay", 1)
            ],
            [
                "[10:35:10] [INFO] Test pipeline bắt đầu.",
                "[10:37:54] [PASS] 24 tests passed.",
                "[10:38:01] [INFO] Test coverage: 86%."
            ]),
        new("production", "Môi trường Sản phẩm", GetSourcePath(projectKey, "production"),
            [
                new($"deploy/{projectKey}/release.yml", "M", 4, 1,
                [
                    new("context", "8", "8", "name: Deploy production"),
                    new("deletion", "9", "", "  replicas: 2"),
                    new("addition", "", "9", "  replicas: 3"),
                    new("addition", "", "10", "  healthCheck: enabled"),
                    new("addition", "", "11", "  rollingUpdate: true")
                ])
            ],
            [
                new("Nguyễn Hoàng Yến", "Phê duyệt kế hoạch phát hành", "Hôm qua, 17:20", 1),
                new("Release Bot", "Phiên bản 1.4.0 đã được triển khai", "Hôm qua, 17:45", 1)
            ],
            [
                "[17:42:12] [INFO] Bắt đầu triển khai phiên bản 1.4.0.",
                "[17:44:38] [PASS] Health check passed.",
                "[17:45:00] [INFO] Deployment completed."
            ])
    ];

    private static string GetSourcePath(string projectKey, string environmentKey) =>
        Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
            "TaskMind",
            "Projects",
            projectKey,
            environmentKey);

    
    private static IReadOnlyList<StaffProjectEnvironment> CreateUnclonedEnvironments() =>
    [
        new("dev", "Môi trường Dev", string.Empty, [], [], []),
        new("test", "Môi trường Test", string.Empty, [], [], []),
        new("production", "Môi trường Sản phẩm", string.Empty, [], [], [])
    ];

    private static string GetInitial(string name) =>
        name.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() is { Length: > 0 } lastName
            ? lastName[..1].ToUpperInvariant()
            : "?";
}

