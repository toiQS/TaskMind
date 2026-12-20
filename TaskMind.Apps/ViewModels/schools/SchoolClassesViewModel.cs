using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolClassesViewModel : SchoolEditableManagementViewModel
{
    private static ObservableCollection<SchoolManagementRecord>? _scheduleRecords;
    private string _editScheduleDays = string.Empty;
    private string _editScheduleTime = string.Empty;
    private string _editScheduleLocation = string.Empty;
    private string _editTeachers = string.Empty;
    private SchoolClassStudent? _selectedStudent;
    private bool _isDetailsPopupOpen;
    private bool _isCreatePopupOpen;

    public SchoolClassesViewModel() : base(
        "Quản lý lớp học",
        "Theo dõi thông tin lớp và lịch học của từng chương trình.",
        GetScheduleRecords())
    {
        InitializeEditState();
        SelectedStudent = SelectedRecord?.Students.FirstOrDefault();
        OpenDetailsCommand = new RelayCommand(OpenDetails);
        CloseDetailsCommand = new RelayCommand(_ => IsDetailsPopupOpen = false);
        OpenCreatePopupCommand = new RelayCommand(_ => OpenCreatePopup());
        CreateClassCommand = new RelayCommand(_ => CreateClass());
        CloseCreatePopupCommand = new RelayCommand(_ => CloseCreatePopup());
        _ = LoadAsync();
    }

    public static ObservableCollection<SchoolManagementRecord> ScheduleRecords => GetScheduleRecords();

    private static ObservableCollection<SchoolManagementRecord> GetScheduleRecords() =>
        _scheduleRecords ??= new ObservableCollection<SchoolManagementRecord>(
        [
            new(Guid.NewGuid(), "Lập trình .NET", "28 học viên",
                teachers: ["Cô Minh · Lập trình phần mềm"],
                scheduleDays: "Thứ 2, Thứ 4, Thứ 6", scheduleTime: "18:30 – 20:00", scheduleLocation: "Phòng A204",
                students:
                [
                    new(Guid.NewGuid(), "HV001", "Nguyễn Minh Anh",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "8,5", "Đã chấm", "Nắm chắc cú pháp và kiểu dữ liệu."),
                        new("Bài tập .NET", "27/11/2026", "9,0", "Đã chấm", "Bài làm tốt, trình bày rõ ràng."),
                        new("Kiểm tra LINQ", "03/12/2026", "—", "Chưa nộp", "Chưa có bài nộp.")
                    ], "minh.anh@taskmind.edu.vn"),
                    new(Guid.NewGuid(), "HV002", "Trần Quốc Bảo",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "7,0", "Đã chấm", "Cần luyện thêm phần xử lý ngoại lệ."),
                        new("Bài tập .NET", "27/11/2026", "8,0", "Đã chấm", "Đạt yêu cầu."),
                        new("Kiểm tra LINQ", "03/12/2026", "6,5", "Đã chấm", "Nên ôn lại truy vấn nhóm.")
                    ], "quoc.bao@taskmind.edu.vn"),
                    new(Guid.NewGuid(), "HV003", "Lê Thu Hà",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "9,5", "Đã chấm", "Kết quả xuất sắc."),
                        new("Bài tập .NET", "27/11/2026", "—", "Đang chờ chấm", "Đã nộp bài.")
                    ], "thu.ha@taskmind.edu.vn"),
                    new(Guid.NewGuid(), "HV004", "Phạm Gia Huy",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "5,5", "Đã chấm", "Cần củng cố kiến thức nền."),
                        new("Bài tập .NET", "27/11/2026", "—", "Chưa nộp", "Chưa có bài nộp.")
                    ], "gia.huy@taskmind.edu.vn")
                ]),
            new(Guid.NewGuid(), "UI/UX căn bản", "22 học viên",
                teachers: ["Thầy Long · Thiết kế sản phẩm"],
                scheduleDays: "Thứ 3, Thứ 5", scheduleTime: "14:00 – 16:00", scheduleLocation: "Phòng B105",
                students:
                [
                    new(Guid.NewGuid(), "HV005", "Đặng Gia Hân",
                    [
                        new("Bố cục và màu sắc", "18/11/2026", "9,0", "Đã chấm", "Bố cục cân đối, màu sắc hài hòa."),
                        new("Prototype ứng dụng", "28/11/2026", "8,0", "Đã chấm", "Luồng thao tác rõ ràng.")
                    ], "gia.han@taskmind.edu.vn"),
                    new(Guid.NewGuid(), "HV006", "Võ Ngọc Mai",
                    [
                        new("Bố cục và màu sắc", "18/11/2026", "7,5", "Đã chấm", "Cần chú ý độ tương phản."),
                        new("Prototype ứng dụng", "28/11/2026", "—", "Đang chờ chấm", "Đã nộp bài.")
                    ], "ngoc.mai@taskmind.edu.vn"),
                    new(Guid.NewGuid(), "HV007", "Nguyễn Hoàng Yến",
                    [
                        new("Bố cục và màu sắc", "18/11/2026", "—", "Chưa nộp", "Chưa có bài nộp.")
                    ], "hoang.yen@taskmind.edu.vn")
                ]),
            new(Guid.NewGuid(), "Phân tích dữ liệu", "18 học viên",
                teachers: ["Cô Trang · Phân tích dữ liệu"],
                scheduleDays: "Thứ 7", scheduleTime: "08:00 – 11:00", scheduleLocation: "Phòng A301",
                students:
                [
                    new(Guid.NewGuid(), "HV008", "Bùi Thanh Tùng",
                    [
                        new("Thống kê mô tả", "21/11/2026", "8,0", "Đã chấm", "Tính toán chính xác."),
                        new("Trực quan hóa dữ liệu", "29/11/2026", "8,5", "Đã chấm", "Biểu đồ phù hợp dữ liệu.")
                    ], "thanh.tung@taskmind.edu.vn"),
                    new(Guid.NewGuid(), "HV009", "Phan Khánh Linh",
                    [
                        new("Thống kê mô tả", "21/11/2026", "9,0", "Đã chấm", "Phân tích tốt."),
                        new("Trực quan hóa dữ liệu", "29/11/2026", "—", "Đang chờ chấm", "Đã nộp bài.")
                    ], "khanh.linh@taskmind.edu.vn")
                ])
        ]);

    public RelayCommand OpenDetailsCommand { get; }
    public RelayCommand CloseDetailsCommand { get; }
    public RelayCommand OpenCreatePopupCommand { get; }
    public RelayCommand CreateClassCommand { get; }
    public RelayCommand CloseCreatePopupCommand { get; }

    public bool IsDetailsPopupOpen
    {
        get => _isDetailsPopupOpen;
        private set => SetProperty(ref _isDetailsPopupOpen, value);
    }

    public bool IsCreatePopupOpen
    {
        get => _isCreatePopupOpen;
        private set => SetProperty(ref _isCreatePopupOpen, value);
    }

    public string EditScheduleDays
    {
        get => _editScheduleDays;
        set => SetProperty(ref _editScheduleDays, value);
    }

    public string EditScheduleTime
    {
        get => _editScheduleTime;
        set => SetProperty(ref _editScheduleTime, value);
    }

    public string EditScheduleLocation
    {
        get => _editScheduleLocation;
        set => SetProperty(ref _editScheduleLocation, value);
    }

    public string EditTeachers
    {
        get => _editTeachers;
        set => SetProperty(ref _editTeachers, value);
    }

    public SchoolClassStudent? SelectedStudent
    {
        get => _selectedStudent;
        set
        {
            if (SetProperty(ref _selectedStudent, value))
            {
                OnPropertyChanged(nameof(HasSelectedStudent));
                OnPropertyChanged(nameof(HasNoSelectedStudent));
                OnPropertyChanged(nameof(HasNoStudentSelected));
                OnPropertyChanged(nameof(HasNoEvaluations));
                OnPropertyChanged(nameof(SelectedStudentEvaluations));
            }
        }
    }

    public bool HasSelectedStudent => SelectedStudent is not null;
    public bool HasNoSelectedStudent => SelectedStudent is null;
    public bool HasNoStudentSelected => HasStudents && HasNoSelectedStudent;
    public bool HasStudents => SelectedRecord?.HasStudents ?? false;
    public bool HasNoClassTeachers => SelectedRecord?.HasNoTeachers ?? true;
    public bool HasClassTeachers => !HasNoClassTeachers;
    public bool HasNoEvaluations => SelectedStudent?.Evaluations.Count == 0;
    public IReadOnlyList<SchoolStudentEvaluation> SelectedStudentEvaluations =>
        SelectedStudent?.Evaluations ?? Array.Empty<SchoolStudentEvaluation>();

    protected override void OnSelectedRecordChanged()
    {
        base.OnSelectedRecordChanged();
        SelectedStudent = SelectedRecord?.Students.FirstOrDefault();
        OnPropertyChanged(nameof(HasNoClassTeachers));
        OnPropertyChanged(nameof(HasClassTeachers));
        OnPropertyChanged(nameof(HasStudents));
        OnPropertyChanged(nameof(HasNoStudentSelected));
    }

    private void OpenDetails(object? parameter)
    {
        if (parameter is not SchoolManagementRecord record || !Records.Contains(record))
            throw new ArgumentException("Lớp học cần xem chi tiết không hợp lệ.", nameof(parameter));

        SelectedRecord = record;
        IsDetailsPopupOpen = true;
    }

    private void OpenCreatePopup()
    {
        NewRecordName = string.Empty;
        NewRecordDetail = string.Empty;
        StatusMessage = string.Empty;
        IsCreatePopupOpen = true;
    }

    private void CreateClass()
    {
        _ = CreateClassAsync();
    }

    private async Task CreateClassAsync()
    {
        var name = NewRecordName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên lớp học.";
            return;
        }

        if (Records.Any(record => record.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            StatusMessage = $"Lớp học “{name}” đã tồn tại.";
            return;
        }

        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            StatusMessage = "Không thể tạo lớp: thiếu organizationId của trường.";
            return;
        }
        var response = await ApiServices.Shared.PostAsync<ClassResponse>(
            $"schools/{schoolId}/classes",
            new { name, description = NewRecordDetail.Trim(), teacherId = (Guid?)null });
        if (!response.Succeeded || response.Data is null)
        {
            StatusMessage = "Không thể tạo lớp: " + response.Message;
            return;
        }
        var record = new SchoolManagementRecord(
            response.Data.Id,
            response.Data.Name,
            response.Data.Description ?? string.Empty,
            isActive: !string.Equals(response.Data.Status, "Inactive", StringComparison.OrdinalIgnoreCase));
        Records.Insert(0, record);
        SelectedRecord = record;
        NewRecordName = string.Empty;
        NewRecordDetail = string.Empty;
        StatusMessage = $"Đã thêm lớp học “{name}” qua API.";
        IsCreatePopupOpen = false;
    }

    private void CloseCreatePopup()
    {
        IsCreatePopupOpen = false;
        NewRecordName = string.Empty;
        NewRecordDetail = string.Empty;
        StatusMessage = string.Empty;
    }

    protected override void LoadAdditionalEditFields(SchoolManagementRecord? record)
    {
        EditScheduleDays = record?.ScheduleDays ?? string.Empty;
        EditScheduleTime = record?.ScheduleTime ?? string.Empty;
        EditScheduleLocation = record?.ScheduleLocation ?? string.Empty;
        EditTeachers = record is null ? string.Empty : string.Join("; ", record.Teachers);
    }

    protected override void SaveAdditionalEditFields(SchoolManagementRecord record)
    {
        record.ScheduleDays = EditScheduleDays.Trim();
        record.ScheduleTime = EditScheduleTime.Trim();
        record.ScheduleLocation = EditScheduleLocation.Trim();
        record.Teachers.Clear();
        foreach (var teacher in EditTeachers.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            record.Teachers.Add(teacher);
    }

    protected override async Task SaveAdditionalEditFieldsAsync(SchoolManagementRecord record)
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            StatusMessage = "Không thể cập nhật lớp: thiếu organizationId của trường.";
            return;
        }
        var response = await ApiServices.Shared.PatchAsync<ClassResponse>(
            $"schools/{schoolId}/classes/{record.Id}",
            new
            {
                name = record.Name,
                description = record.Detail,
                teacherId = (Guid?)null
            });
        if (!response.Succeeded)
        {
            StatusMessage = "Không thể cập nhật lớp: " + response.Message;
            return;
        }
        StatusMessage = $"Đã lưu thay đổi lớp “{record.Name}” qua API.";
    }

    public sealed record ClassPage(IReadOnlyList<ClassResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ClassResponse(Guid Id, string Name, string? Description, Guid? TeacherId,
        int StudentCount, string Status);

    private async Task LoadAsync()
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            DataNotice = "Không thể tải lớp: thiếu organizationId của trường.";
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        var response = await ApiServices.Shared.GetAsync<ClassPage>(
            $"schools/{schoolId}/classes?page=1&pageSize=50");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API: " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        Records.Clear();
        foreach (var item in response.Data.Items)
        {
            Records.Add(new SchoolManagementRecord(
                item.Id,
                item.Name,
                item.Description ?? string.Empty,
                isActive: !string.Equals(item.Status, "Inactive", StringComparison.OrdinalIgnoreCase)));
        }
        SelectedRecord = Records.FirstOrDefault();
        DataNotice = "DANH SÁCH LỚP TỪ API";
        OnPropertyChanged(nameof(DataNotice));
    }
}

