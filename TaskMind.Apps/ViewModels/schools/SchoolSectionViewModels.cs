using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolOverviewViewModel : ViewModelBase
{
    public SchoolOverviewViewModel()
    {
        Metrics =
        [
            new("Phòng ban", "6", "Các đơn vị đang hoạt động", "P"),
            new("Lớp học", "24", "18 lớp đang diễn ra", "L"),
            new("Bộ môn", "8", "Chương trình đào tạo", "B"),
            new("Hội thoại mới", "5", "Trao đổi trong hôm nay", "H")
        ];
        Activities =
        [
            new("Phòng Công nghệ", "Đã cập nhật kế hoạch học kỳ mới.", "Đã cập nhật", "10 phút trước"),
            new("Lớp Lập trình .NET", "Cô Minh · 28 học viên", "Đang diễn ra", "Hôm nay"),
            new("Bộ môn Thiết kế", "Đã phân công giảng viên phụ trách.", "Hoàn thành", "Hôm qua")
        ];
    }

    public ObservableCollection<SchoolMetric> Metrics { get; }
    public ObservableCollection<SchoolActivity> Activities { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

public abstract class SchoolManagementViewModel : ViewModelBase
{
    private SchoolManagementRecord? _selectedRecord;
    private string _newRecordName = string.Empty;
    private string _newRecordDetail = string.Empty;
    private string _statusMessage = string.Empty;
    private int _nextId;

    protected SchoolManagementViewModel(
        string title,
        string description,
        IEnumerable<SchoolManagementRecord> records)
    {
        Title = title;
        Description = description;
        Records = records as ObservableCollection<SchoolManagementRecord>
            ?? new ObservableCollection<SchoolManagementRecord>(records);
        _nextId = Records.Count + 1;
        _selectedRecord = Records.FirstOrDefault();
        CreateRecordCommand = new RelayCommand(_ => CreateRecord());
        ToggleStatusCommand = new RelayCommand(_ => ToggleStatus(), _ => SelectedRecord is not null);
        DeleteRecordCommand = new RelayCommand(_ => DeleteRecord(), _ => SelectedRecord is not null);
    }

    public string Title { get; }
    public string Description { get; }
    public string DataNotice => "Thay đổi chỉ được lưu trong bản xem trước, chưa kết nối API.";
    public ObservableCollection<SchoolManagementRecord> Records { get; }
    public RelayCommand CreateRecordCommand { get; }
    public RelayCommand ToggleStatusCommand { get; }
    public RelayCommand DeleteRecordCommand { get; }
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public SchoolManagementRecord? SelectedRecord
    {
        get => _selectedRecord;
        set
        {
            if (SetProperty(ref _selectedRecord, value))
            {
                OnSelectedRecordChanged();
                CommandManager.InvalidateRequerySuggested();
                OnPropertyChanged(nameof(HasSelectedRecord));
            }
        }
    }

    public bool HasSelectedRecord => SelectedRecord is not null;

    public string NewRecordName
    {
        get => _newRecordName;
        set => SetProperty(ref _newRecordName, value);
    }

    public string NewRecordDetail
    {
        get => _newRecordDetail;
        set => SetProperty(ref _newRecordDetail, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        protected set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    protected virtual void OnSelectedRecordChanged()
    {
    }

    private void CreateRecord()
    {
        var name = NewRecordName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên trước khi tạo danh mục.";
            return;
        }

        var record = CreateRecordModel(name, NewRecordDetail.Trim());
        Records.Insert(0, record);
        SelectedRecord = record;
        NewRecordName = string.Empty;
        NewRecordDetail = string.Empty;
        StatusMessage = $"Đã thêm “{name}” vào bản xem trước.";
    }

    protected SchoolManagementRecord CreateRecordModel(string name, string detail) =>
        new($"{Title}-{_nextId++:000}", name, detail);

    private void ToggleStatus()
    {
        if (SelectedRecord is null)
            return;

        SelectedRecord.IsActive = !SelectedRecord.IsActive;
        StatusMessage = $"Đã cập nhật trạng thái “{SelectedRecord.Name}” trong bản xem trước.";
    }

    private void DeleteRecord()
    {
        if (SelectedRecord is null)
            return;

        var deletedRecord = SelectedRecord;
        var index = Records.IndexOf(deletedRecord);
        Records.Remove(deletedRecord);
        SelectedRecord = Records.Count == 0 ? null : Records[Math.Min(index, Records.Count - 1)];
        StatusMessage = $"Đã xóa “{deletedRecord.Name}” khỏi bản xem trước.";
    }
}

public abstract class SchoolEditableManagementViewModel : SchoolManagementViewModel
{
    private string _editName = string.Empty;
    private string _editDetail = string.Empty;
    private bool _isEditing;

    protected SchoolEditableManagementViewModel(
        string title,
        string description,
        IEnumerable<SchoolManagementRecord> records) : base(title, description, records)
    {
        EditRecordCommand = new RelayCommand(_ => BeginEdit(), _ => SelectedRecord is not null && !IsEditing);
        SaveRecordCommand = new RelayCommand(_ => SaveEdit(), _ => SelectedRecord is not null && IsEditing);
        CancelEditCommand = new RelayCommand(_ => CancelEdit(), _ => IsEditing);
    }

    public RelayCommand EditRecordCommand { get; }
    public RelayCommand SaveRecordCommand { get; }
    public RelayCommand CancelEditCommand { get; }

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (SetProperty(ref _isEditing, value))
            {
                OnPropertyChanged(nameof(IsReadOnly));
                OnPropertyChanged(nameof(IsNotEditing));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool IsReadOnly => !IsEditing;
    public bool IsNotEditing => !IsEditing;

    public string EditName
    {
        get => _editName;
        set => SetProperty(ref _editName, value);
    }

    public string EditDetail
    {
        get => _editDetail;
        set => SetProperty(ref _editDetail, value);
    }

    protected void InitializeEditState() => LoadEditFields();

    protected override void OnSelectedRecordChanged()
    {
        IsEditing = false;
        LoadEditFields();
    }

    protected virtual void LoadAdditionalEditFields(SchoolManagementRecord? record)
    {
    }

    protected virtual void SaveAdditionalEditFields(SchoolManagementRecord record)
    {
    }

    private void LoadEditFields()
    {
        EditName = SelectedRecord?.Name ?? string.Empty;
        EditDetail = SelectedRecord?.Detail ?? string.Empty;
        LoadAdditionalEditFields(SelectedRecord);
    }

    private void BeginEdit()
    {
        if (SelectedRecord is null)
            return;

        EditName = SelectedRecord.Name;
        EditDetail = SelectedRecord.Detail;
        LoadAdditionalEditFields(SelectedRecord);
        IsEditing = true;
        StatusMessage = string.Empty;
    }

    private void SaveEdit()
    {
        if (SelectedRecord is null)
            return;

        var name = EditName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Tên không được để trống.";
            return;
        }

        SelectedRecord.Name = name;
        SelectedRecord.Detail = EditDetail.Trim();
        SaveAdditionalEditFields(SelectedRecord);
        IsEditing = false;
        StatusMessage = $"Đã lưu thay đổi “{name}” trong bản xem trước.";
    }

    private void CancelEdit()
    {
        if (SelectedRecord is not null)
        {
            EditName = SelectedRecord.Name;
            EditDetail = SelectedRecord.Detail;
            LoadAdditionalEditFields(SelectedRecord);
        }

        IsEditing = false;
        StatusMessage = "Đã hủy chỉnh sửa.";
    }
}

public sealed class SchoolDepartmentsViewModel : SchoolEditableManagementViewModel
{
    public SchoolDepartmentsViewModel() : base(
        "Quản lý phòng ban",
        "Tổ chức các đơn vị và đầu mối phụ trách trong nhà trường.",
        [
            new("DEPT-001", "Phòng Đào tạo", "Quản lý kế hoạch và chương trình đào tạo.", teachers:
                ["Nguyễn Thu Hà · Toán học", "Trần Minh Quân · Vật lý"]),
            new("DEPT-002", "Phòng Công nghệ", "Hỗ trợ nền tảng và thiết bị học tập.", teachers:
                ["Lê Quốc Long · Công nghệ thông tin", "Phạm Ngọc Mai · Khoa học dữ liệu"]),
            new("DEPT-003", "Phòng Công tác học viên", "Hỗ trợ và theo dõi học viên.", teachers:
                ["Võ Thanh Tâm · Công tác học viên"])
        ])
    {
        InitializeEditState();
    }
}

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
    }

    public static ObservableCollection<SchoolManagementRecord> ScheduleRecords => GetScheduleRecords();

    private static ObservableCollection<SchoolManagementRecord> GetScheduleRecords() =>
        _scheduleRecords ??= new ObservableCollection<SchoolManagementRecord>(
        [
            new("CLASS-001", "Lập trình .NET", "28 học viên",
                teachers: ["Cô Minh · Lập trình phần mềm"],
                scheduleDays: "Thứ 2, Thứ 4, Thứ 6", scheduleTime: "18:30 – 20:00", scheduleLocation: "Phòng A204",
                students:
                [
                    new("STU-001", "HV001", "Nguyễn Minh Anh",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "8,5", "Đã chấm", "Nắm chắc cú pháp và kiểu dữ liệu."),
                        new("Bài tập .NET", "27/11/2026", "9,0", "Đã chấm", "Bài làm tốt, trình bày rõ ràng."),
                        new("Kiểm tra LINQ", "03/12/2026", "—", "Chưa nộp", "Chưa có bài nộp.")
                    ], "minh.anh@taskmind.edu.vn"),
                    new("STU-002", "HV002", "Trần Quốc Bảo",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "7,0", "Đã chấm", "Cần luyện thêm phần xử lý ngoại lệ."),
                        new("Bài tập .NET", "27/11/2026", "8,0", "Đã chấm", "Đạt yêu cầu."),
                        new("Kiểm tra LINQ", "03/12/2026", "6,5", "Đã chấm", "Nên ôn lại truy vấn nhóm.")
                    ], "quoc.bao@taskmind.edu.vn"),
                    new("STU-003", "HV003", "Lê Thu Hà",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "9,5", "Đã chấm", "Kết quả xuất sắc."),
                        new("Bài tập .NET", "27/11/2026", "—", "Đang chờ chấm", "Đã nộp bài.")
                    ], "thu.ha@taskmind.edu.vn"),
                    new("STU-004", "HV004", "Phạm Gia Huy",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "5,5", "Đã chấm", "Cần củng cố kiến thức nền."),
                        new("Bài tập .NET", "27/11/2026", "—", "Chưa nộp", "Chưa có bài nộp.")
                    ], "gia.huy@taskmind.edu.vn")
                ]),
            new("CLASS-002", "UI/UX căn bản", "22 học viên",
                teachers: ["Thầy Long · Thiết kế sản phẩm"],
                scheduleDays: "Thứ 3, Thứ 5", scheduleTime: "14:00 – 16:00", scheduleLocation: "Phòng B105",
                students:
                [
                    new("STU-005", "HV005", "Đặng Gia Hân",
                    [
                        new("Bố cục và màu sắc", "18/11/2026", "9,0", "Đã chấm", "Bố cục cân đối, màu sắc hài hòa."),
                        new("Prototype ứng dụng", "28/11/2026", "8,0", "Đã chấm", "Luồng thao tác rõ ràng.")
                    ], "gia.han@taskmind.edu.vn"),
                    new("STU-006", "HV006", "Võ Ngọc Mai",
                    [
                        new("Bố cục và màu sắc", "18/11/2026", "7,5", "Đã chấm", "Cần chú ý độ tương phản."),
                        new("Prototype ứng dụng", "28/11/2026", "—", "Đang chờ chấm", "Đã nộp bài.")
                    ], "ngoc.mai@taskmind.edu.vn"),
                    new("STU-007", "HV007", "Nguyễn Hoàng Yến",
                    [
                        new("Bố cục và màu sắc", "18/11/2026", "—", "Chưa nộp", "Chưa có bài nộp.")
                    ], "hoang.yen@taskmind.edu.vn")
                ]),
            new("CLASS-003", "Phân tích dữ liệu", "18 học viên",
                teachers: ["Cô Trang · Phân tích dữ liệu"],
                scheduleDays: "Thứ 7", scheduleTime: "08:00 – 11:00", scheduleLocation: "Phòng A301",
                students:
                [
                    new("STU-008", "HV008", "Bùi Thanh Tùng",
                    [
                        new("Thống kê mô tả", "21/11/2026", "8,0", "Đã chấm", "Tính toán chính xác."),
                        new("Trực quan hóa dữ liệu", "29/11/2026", "8,5", "Đã chấm", "Biểu đồ phù hợp dữ liệu.")
                    ], "thanh.tung@taskmind.edu.vn"),
                    new("STU-009", "HV009", "Phan Khánh Linh",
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

        var record = CreateRecordModel(name, NewRecordDetail.Trim());
        Records.Insert(0, record);
        SelectedRecord = record;
        NewRecordName = string.Empty;
        NewRecordDetail = string.Empty;
        StatusMessage = $"Đã thêm lớp học “{name}” vào bản xem trước.";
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
}

public sealed class SchoolSubjectsViewModel : SchoolEditableManagementViewModel
{
    private static ObservableCollection<SchoolManagementRecord>? _subjectRecords;
    private SchoolSubjectTeacher? _selectedSubjectTeacher;
    private SchoolManagementRecord? _selectedTransferTarget;
    private string _transferReason = string.Empty;

    public SchoolSubjectsViewModel() : base(
        "Quản lý bộ môn",
        "Quản lý các bộ môn chuyên môn và chương trình liên quan.",
        GetSubjectRecords())
    {
        InitializeEditState();
        ImportExcelCommand = new RelayCommand(_ => ImportExcel());
        TransferTeacherCommand = new RelayCommand(_ => TransferTeacher(), CanTransferTeacher);
        SelectedSubjectTeacher = SelectedRecord?.SubjectTeachers.FirstOrDefault();
        RefreshTransferTargets();
    }

    public static ObservableCollection<SchoolManagementRecord> SubjectRecords => GetSubjectRecords();

    private static ObservableCollection<SchoolManagementRecord> GetSubjectRecords() =>
        _subjectRecords ??= new ObservableCollection<SchoolManagementRecord>(
        [
            new("SUBJECT-001", "Công nghệ thông tin", "6 lớp · 3 giảng viên minh họa",
                subjectTeachers:
                [
                    new("TEACHER-001", "Lê Quốc Long", "Lập trình phần mềm"),
                    new("TEACHER-002", "Phạm Ngọc Mai", "Khoa học dữ liệu"),
                    new("TEACHER-003", "Trần Minh Quân", "Cơ sở dữ liệu")
                ]),
            new("SUBJECT-002", "Thiết kế sản phẩm", "4 lớp · 2 giảng viên minh họa",
                subjectTeachers:
                [
                    new("TEACHER-004", "Nguyễn Thu Hà", "Thiết kế giao diện"),
                    new("TEACHER-005", "Võ Thanh Tâm", "Trải nghiệm người dùng")
                ]),
            new("SUBJECT-003", "Kinh doanh", "3 lớp · 2 giảng viên minh họa",
                subjectTeachers:
                [
                    new("TEACHER-006", "Đặng Gia Hân", "Marketing"),
                    new("TEACHER-007", "Bùi Thanh Tùng", "Quản trị kinh doanh")
                ])
        ]);

    public RelayCommand ImportExcelCommand { get; }
    public RelayCommand TransferTeacherCommand { get; }
    public ObservableCollection<SchoolTeacherTransferAudit> TransferHistory { get; } = [];
    public ObservableCollection<SchoolManagementRecord> TransferTargets { get; } = [];
    public bool HasSelectedSubjectTeacher => SelectedSubjectTeacher is not null;
    public bool HasTransferHistory => TransferHistory.Count > 0;
    public bool HasTransferTargets => TransferTargets.Count > 0;

    public SchoolSubjectTeacher? SelectedSubjectTeacher
    {
        get => _selectedSubjectTeacher;
        set
        {
            if (SetProperty(ref _selectedSubjectTeacher, value))
            {
                OnPropertyChanged(nameof(HasSelectedSubjectTeacher));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public SchoolManagementRecord? SelectedTransferTarget
    {
        get => _selectedTransferTarget;
        set
        {
            if (SetProperty(ref _selectedTransferTarget, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public string TransferReason
    {
        get => _transferReason;
        set
        {
            if (SetProperty(ref _transferReason, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    protected override void OnSelectedRecordChanged()
    {
        base.OnSelectedRecordChanged();
        SelectedSubjectTeacher = SelectedRecord?.SubjectTeachers.FirstOrDefault();
        RefreshTransferTargets();
    }

    private void RefreshTransferTargets()
    {
        TransferTargets.Clear();
        foreach (var subject in Records.Where(record => record != SelectedRecord))
            TransferTargets.Add(subject);

        SelectedTransferTarget = TransferTargets.FirstOrDefault();
        OnPropertyChanged(nameof(HasTransferTargets));
    }

    private bool CanTransferTeacher(object? _) =>
        SelectedRecord is not null &&
        SelectedSubjectTeacher is not null &&
        SelectedTransferTarget is not null &&
        SelectedTransferTarget != SelectedRecord;

    private void TransferTeacher()
    {
        if (!CanTransferTeacher(null) ||
            SelectedRecord is null ||
            SelectedSubjectTeacher is null ||
            SelectedTransferTarget is null)
        {
            StatusMessage = "Vui lòng chọn giảng viên, bộ môn đích và nhập lý do điều chuyển.";
            return;
        }

        var source = SelectedRecord;
        var target = SelectedTransferTarget;
        var teacher = SelectedSubjectTeacher;
        var reason = TransferReason.Trim();
        if (reason.Length == 0)
        {
            StatusMessage = "Lý do điều chuyển không được để trống.";
            return;
        }

        if (!source.SubjectTeachers.Remove(teacher))
            throw new InvalidOperationException("Giảng viên không còn thuộc bộ môn nguồn đã chọn.");

        target.SubjectTeachers.Add(teacher);
        TransferHistory.Insert(0, new SchoolTeacherTransferAudit(
            teacher.Name,
            source.Name,
            target.Name,
            reason,
            DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
        SelectedSubjectTeacher = source.SubjectTeachers.FirstOrDefault();
        TransferReason = string.Empty;
        StatusMessage = $"Đã điều chuyển {teacher.Name} từ “{source.Name}” sang “{target.Name}” trong bản xem trước.";
        OnPropertyChanged(nameof(HasTransferHistory));
    }

    private void ImportExcel()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Chọn tệp Excel danh sách bộ môn",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var importedRows = SchoolExcelImportService.ReadSubjects(dialog.FileName);
            var knownNames = new HashSet<string>(
                Records.Select(record => record.Name),
                StringComparer.OrdinalIgnoreCase);
            var addedCount = 0;
            var duplicateCount = 0;

            foreach (var row in importedRows)
            {
                if (!knownNames.Add(row.Name))
                {
                    duplicateCount++;
                    continue;
                }

                Records.Add(CreateRecordModel(row.Name, row.Detail));
                addedCount++;
            }

            StatusMessage = addedCount == 0 && duplicateCount > 0
                ? $"Không có bộ môn mới để nhập; {duplicateCount} tên đã tồn tại."
                : addedCount == 0
                    ? "Không có bộ môn mới hợp lệ để nhập."
                : duplicateCount == 0
                    ? $"Đã nhập {addedCount} bộ môn từ tệp Excel vào bản xem trước."
                    : $"Đã nhập {addedCount} bộ môn; bỏ qua {duplicateCount} tên bị trùng.";
        }
        catch (InvalidDataException exception)
        {
            StatusMessage = $"Không thể nhập tệp Excel: {exception.Message}";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidOperationException
                or OverflowException or System.Xml.XmlException)
        {
            StatusMessage = $"Không thể nhập tệp Excel: {exception.Message}";
        }
    }
}

public sealed class SchoolConversationsViewModel : ViewModelBase
{
    private readonly ConversationMessageViewCollection _selectedMessages;
    private Conversation? _selectedConversation;
    private string _messageText = string.Empty;
    private string _newConversationName = string.Empty;
    private string _statusMessage = string.Empty;

    public SchoolConversationsViewModel()
    {
        Conversations = ConversationStore.SchoolConversations;
        _selectedConversation = Conversations[0];
        _selectedMessages = new ConversationMessageViewCollection("school-admin");
        _selectedMessages.SetSource(_selectedConversation);
        CreateConversationCommand = new RelayCommand(_ => CreateConversation());
        SendMessageCommand = new RelayCommand(_ => SendMessage());
    }

    public ObservableCollection<Conversation> Conversations { get; }
    public ObservableCollection<ConversationMessageView> SelectedMessages => _selectedMessages;
    public RelayCommand CreateConversationCommand { get; }
    public RelayCommand SendMessageCommand { get; }
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasMessages => SelectedConversation?.Messages.Count > 0;

    public Conversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            var previous = _selectedConversation;
            if (SetProperty(ref _selectedConversation, value))
            {
                if (previous is not null)
                    previous.Messages.CollectionChanged -= OnSelectedMessagesChanged;
                if (value is not null)
                    value.Messages.CollectionChanged += OnSelectedMessagesChanged;
                _selectedMessages.SetSource(value);
                OnPropertyChanged(nameof(HasMessages));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string MessageText
    {
        get => _messageText;
        set => SetProperty(ref _messageText, value);
    }

    public string NewConversationName
    {
        get => _newConversationName;
        set => SetProperty(ref _newConversationName, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public string DataNotice => "HỘI THOẠI MINH HỌA · TIN NHẮN CHƯA GỬI LÊN API";

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(HasMessages));

    private void CreateConversation()
    {
        var name = NewConversationName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên hội thoại.";
            return;
        }

        var conversation = new Conversation(
            $"CHAT-{Conversations.Count + 1:000}",
            name,
            "Trao đổi nội bộ · Nhà trường",
            Array.Empty<ConversationMessage>(),
            [new("teacher-minh", "Cô Minh", "Giảng viên", "Giảng viên", null, "Thành viên")]);
        Conversations.Insert(0, conversation);
        SelectedConversation = conversation;
        NewConversationName = string.Empty;
        StatusMessage = $"Đã tạo hội thoại “{name}” trong bản xem trước.";
    }

    private void SendMessage()
    {
        if (SelectedConversation is null)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;

        SelectedConversation.AddMessage(
            new ConversationMessage(
                "school-admin", "Quản trị nhà trường", content, DateTime.Now.ToString("HH:mm")));
        MessageText = string.Empty;
        StatusMessage = "Tin nhắn đã được thêm vào bản xem trước.";
    }
}
