using System.Collections.ObjectModel;
using System.Globalization;
using System.ComponentModel;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherClassesViewModel : ViewModelBase
{
    private TeacherClass? _selectedClass;
    private bool _isDetailsOpen;
    private bool _isEditing;
    private string _newClassName = string.Empty;
    private string _newClassDetail = string.Empty;
    private string _editName = string.Empty;
    private string _editDetail = string.Empty;
    private string _editScheduleDays = string.Empty;
    private string _editScheduleTime = string.Empty;
    private string _editLocation = string.Empty;
    private string _statusMessage = string.Empty;
    private int _nextClassId = 4;

    public TeacherClassesViewModel()
    {
        Classes =
        [
            new("CLASS-001", "Lập trình .NET", "Lớp lập trình ứng dụng với C# và .NET.",
                "Thứ 2, Thứ 4, Thứ 6", "18:30 – 20:00", "Phòng A204", true,
                [
                    new("STU-001", "HV001", "Nguyễn Minh Anh",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "8,5", "Đã chấm", "Nắm chắc cú pháp và kiểu dữ liệu."),
                        new("Bài tập .NET", "27/11/2026", "9,0", "Đã chấm", "Bài làm tốt, trình bày rõ ràng.")
                    ]),
                    new("STU-002", "HV002", "Trần Quốc Bảo",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "7,0", "Đã chấm", "Cần luyện thêm phần xử lý ngoại lệ."),
                        new("Bài tập .NET", "27/11/2026", "—", "Chờ chấm", "Đã nộp bài.")
                    ]),
                    new("STU-003", "HV003", "Lê Thu Hà",
                    [
                        new("Kiểm tra C# cơ bản", "20/11/2026", "9,5", "Đã chấm", "Kết quả tốt.")
                    ])
                ]),
            new("CLASS-002", "UI/UX căn bản", "Thiết kế giao diện và trải nghiệm người dùng.",
                "Thứ 3, Thứ 5", "14:00 – 16:00", "Phòng B105", true,
                [
                    new("STU-004", "HV004", "Đặng Gia Hân",
                    [
                        new("Bố cục và màu sắc", "18/11/2026", "9,0", "Đã chấm", "Bố cục cân đối, màu sắc hài hòa.")
                    ]),
                    new("STU-005", "HV005", "Võ Ngọc Mai",
                    [
                        new("Prototype ứng dụng", "28/11/2026", "—", "Chờ chấm", "Đã nộp bài.")
                    ])
                ]),
            new("CLASS-003", "Phân tích dữ liệu", "Thực hành xử lý và trực quan hóa dữ liệu.",
                "Thứ 7", "08:00 – 11:00", "Phòng A301", true,
                [
                    new("STU-006", "HV006", "Bùi Thanh Tùng",
                    [
                        new("Thống kê mô tả", "21/11/2026", "8,0", "Đã chấm", "Tính toán chính xác.")
                    ]),
                    new("STU-007", "HV007", "Phan Khánh Linh",
                    [
                        new("Trực quan hóa dữ liệu", "29/11/2026", "—", "Chưa nộp", "Chưa có bài nộp.")
                    ])
                ])
        ];

        CreateClassCommand = new RelayCommand(_ => CreateClass());
        OpenClassDetailsCommand = new RelayCommand(OpenClassDetails);
        CloseDetailsCommand = new RelayCommand(_ => IsDetailsOpen = false);
        BeginEditCommand = new RelayCommand(_ => BeginEdit(), _ => SelectedClass is not null && !IsEditing);
        SaveEditCommand = new RelayCommand(_ => SaveEdit(), _ => SelectedClass is not null && IsEditing);
        CancelEditCommand = new RelayCommand(_ => CancelEdit(), _ => IsEditing);
        ToggleStatusCommand = new RelayCommand(_ => ToggleStatus(), _ => SelectedClass is not null && !IsEditing);
        DeleteClassCommand = new RelayCommand(_ => DeleteClass(), _ => SelectedClass is not null && !IsEditing);
    }

    public ObservableCollection<TeacherClass> Classes { get; }
    public RelayCommand CreateClassCommand { get; }
    public RelayCommand OpenClassDetailsCommand { get; }
    public RelayCommand CloseDetailsCommand { get; }
    public RelayCommand BeginEditCommand { get; }
    public RelayCommand SaveEditCommand { get; }
    public RelayCommand CancelEditCommand { get; }
    public RelayCommand ToggleStatusCommand { get; }
    public RelayCommand DeleteClassCommand { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · THAY ĐỔI CHỈ LƯU TRONG PHIÊN XEM TRƯỚC";
    public bool HasClasses => Classes.Count > 0;
    public bool HasNoClasses => !HasClasses;
    public bool HasSelectedClass => SelectedClass is not null;

    public TeacherClass? SelectedClass
    {
        get => _selectedClass;
        private set
        {
            if (!SetProperty(ref _selectedClass, value))
                return;
            OnPropertyChanged(nameof(HasSelectedClass));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsDetailsOpen
    {
        get => _isDetailsOpen;
        private set => SetProperty(ref _isDetailsOpen, value);
    }

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (!SetProperty(ref _isEditing, value))
                return;
            OnPropertyChanged(nameof(IsNotEditing));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsNotEditing => !IsEditing;

    public string NewClassName
    {
        get => _newClassName;
        set => SetProperty(ref _newClassName, value);
    }

    public string NewClassDetail
    {
        get => _newClassDetail;
        set => SetProperty(ref _newClassDetail, value);
    }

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

    public string EditLocation
    {
        get => _editLocation;
        set => SetProperty(ref _editLocation, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private void CreateClass()
    {
        var name = NewClassName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên lớp.";
            return;
        }

        var newClass = new TeacherClass(
            $"CLASS-{_nextClassId++:000}",
            name,
            NewClassDetail.Trim(),
            "Chưa xếp lịch",
            "Chưa xác định",
            "Chưa phân phòng",
            true,
            Array.Empty<TeacherClassStudent>());
        Classes.Insert(0, newClass);
        NewClassName = string.Empty;
        NewClassDetail = string.Empty;
        OnPropertyChanged(nameof(HasClasses));
        OnPropertyChanged(nameof(HasNoClasses));
        StatusMessage = $"Đã thêm lớp “{name}” vào bản xem trước.";
    }

    private void OpenClassDetails(object? parameter)
    {
        if (parameter is not TeacherClass teacherClass || !Classes.Contains(teacherClass))
            throw new ArgumentException("Lớp học cần xem chi tiết không hợp lệ.", nameof(parameter));

        SelectedClass = teacherClass;
        LoadEditFields();
        IsEditing = false;
        IsDetailsOpen = true;
        StatusMessage = string.Empty;
    }

    private void BeginEdit()
    {
        if (SelectedClass is null)
            return;
        LoadEditFields();
        IsEditing = true;
        StatusMessage = string.Empty;
    }

    private void SaveEdit()
    {
        if (SelectedClass is null)
            return;

        var name = EditName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Tên lớp không được để trống.";
            return;
        }

        SelectedClass.Name = name;
        SelectedClass.Detail = EditDetail.Trim();
        SelectedClass.ScheduleDays = EditScheduleDays.Trim();
        SelectedClass.ScheduleTime = EditScheduleTime.Trim();
        SelectedClass.Location = EditLocation.Trim();
        IsEditing = false;
        StatusMessage = $"Đã lưu thay đổi lớp “{name}” trong bản xem trước.";
    }

    private void CancelEdit()
    {
        LoadEditFields();
        IsEditing = false;
        StatusMessage = "Đã hủy chỉnh sửa lớp.";
    }

    private void ToggleStatus()
    {
        if (SelectedClass is null)
            return;

        SelectedClass.IsActive = !SelectedClass.IsActive;
        StatusMessage = $"Đã cập nhật trạng thái lớp “{SelectedClass.Name}” trong bản xem trước.";
    }

    private void DeleteClass()
    {
        if (SelectedClass is null)
            return;

        var deleted = SelectedClass;
        Classes.Remove(deleted);
        SelectedClass = Classes.FirstOrDefault();
        IsDetailsOpen = false;
        OnPropertyChanged(nameof(HasClasses));
        OnPropertyChanged(nameof(HasNoClasses));
        StatusMessage = $"Đã xóa lớp “{deleted.Name}” khỏi bản xem trước.";
    }

    private void LoadEditFields()
    {
        EditName = SelectedClass?.Name ?? string.Empty;
        EditDetail = SelectedClass?.Detail ?? string.Empty;
        EditScheduleDays = SelectedClass?.ScheduleDays ?? string.Empty;
        EditScheduleTime = SelectedClass?.ScheduleTime ?? string.Empty;
        EditLocation = SelectedClass?.Location ?? string.Empty;
    }
}

public sealed class TeacherScheduleViewModel : ViewModelBase
{
    private const string PreviewTeacherName = "Cô Minh";
    private readonly HashSet<SchoolManagementRecord> _observedSchoolRecords = [];
    private DateTime _weekStart;
    private DateTime _selectedDate;
    private DateTime? _newEventDate;
    private string _newEventTitle = string.Empty;
    private string _newEventType = string.Empty;
    private string _newEventTime = string.Empty;
    private string _newEventLocation = string.Empty;
    private string _newEventContext = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isCreateDialogOpen;
    private int _nextEventId = 6;

    public TeacherScheduleViewModel()
    {
        _weekStart = GetMonday(DateTime.Today);
        _selectedDate = DateTime.Today;
        WeekDays = [];
        ScheduleTypes = ["Giảng dạy", "Thỉnh giảng nội bộ", "Hỗ trợ giảng dạy"];
        _newEventType = ScheduleTypes[0];
        Events = [];
        Events.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(SelectedDayEvents));
            OnPropertyChanged(nameof(HasNoSelectedDayEvents));
        };
        var schoolClasses = SchoolClassesViewModel.ScheduleRecords;
        schoolClasses.CollectionChanged += (_, _) => ObserveSchoolClassesAndRefresh(schoolClasses);
        ObserveSchoolClassesAndRefresh(schoolClasses);
        BuildWeekDays();

        SelectDayCommand = new RelayCommand(SelectDay);
        PreviousWeekCommand = new RelayCommand(_ => ChangeWeek(-7));
        NextWeekCommand = new RelayCommand(_ => ChangeWeek(7));
        OpenCreateEventCommand = new RelayCommand(_ => OpenCreateEvent());
        CloseCreateEventCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
        CreateEventCommand = new RelayCommand(_ => CreateEvent());
        RemoveEventCommand = new RelayCommand(RemoveEvent);
    }

    public ObservableCollection<TeacherCalendarDay> WeekDays { get; }
    public ObservableCollection<TeacherScheduleEntry> Events { get; }
    public ObservableCollection<string> ScheduleTypes { get; }
    public RelayCommand SelectDayCommand { get; }
    public RelayCommand PreviousWeekCommand { get; }
    public RelayCommand NextWeekCommand { get; }
    public RelayCommand OpenCreateEventCommand { get; }
    public RelayCommand CloseCreateEventCommand { get; }
    public RelayCommand CreateEventCommand { get; }
    public RelayCommand RemoveEventCommand { get; }
    public string DataNotice => $"LỊCH TỰ ĐỘNG TỪ NHÀ TRƯỜNG · ĐANG XEM LỊCH CỦA {PreviewTeacherName.ToUpperInvariant()} · BẢN XEM TRƯỚC";
    public string WeekLabel => $"{_weekStart:dd/MM} – {_weekStart.AddDays(6):dd/MM/yyyy}";
    public string SelectedDateLabel => _selectedDate.ToString("dddd, dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN"));
    public IReadOnlyList<TeacherScheduleEntry> SelectedDayEvents => Events
        .Where(item => item.Date.Date == _selectedDate.Date)
        .OrderBy(item => item.Time, StringComparer.Ordinal)
        .ToArray();
    public bool HasNoSelectedDayEvents => SelectedDayEvents.Count == 0;

    public DateTime? NewEventDate
    {
        get => _newEventDate;
        set => SetProperty(ref _newEventDate, value);
    }

    public string NewEventTitle
    {
        get => _newEventTitle;
        set => SetProperty(ref _newEventTitle, value);
    }

    public string NewEventType
    {
        get => _newEventType;
        set => SetProperty(ref _newEventType, value);
    }

    public string NewEventTime
    {
        get => _newEventTime;
        set => SetProperty(ref _newEventTime, value);
    }

    public string NewEventLocation
    {
        get => _newEventLocation;
        set => SetProperty(ref _newEventLocation, value);
    }

    public string NewEventContext
    {
        get => _newEventContext;
        set => SetProperty(ref _newEventContext, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set => SetProperty(ref _isCreateDialogOpen, value);
    }

    private void SelectDay(object? parameter)
    {
        if (parameter is not TeacherCalendarDay day || !WeekDays.Contains(day))
            throw new ArgumentException("Ngày cần chọn không hợp lệ.", nameof(parameter));

        SetSelectedDate(day.Date);
    }

    private void ChangeWeek(int days)
    {
        _weekStart = _weekStart.AddDays(days);
        OnPropertyChanged(nameof(WeekLabel));
        RefreshSchoolScheduleEvents();
        SetSelectedDate(_weekStart);
        BuildWeekDays();
    }

    private void ObserveSchoolClassesAndRefresh(ObservableCollection<SchoolManagementRecord> schoolClasses)
    {
        foreach (var record in _observedSchoolRecords.Where(record => !schoolClasses.Contains(record)).ToArray())
        {
            record.PropertyChanged -= OnSchoolClassChanged;
            _observedSchoolRecords.Remove(record);
        }

        foreach (var record in schoolClasses)
        {
            if (_observedSchoolRecords.Add(record))
                record.PropertyChanged += OnSchoolClassChanged;
        }

        RefreshSchoolScheduleEvents();
    }

    private void OnSchoolClassChanged(object? sender, PropertyChangedEventArgs e) =>
        RefreshSchoolScheduleEvents();

    private void RefreshSchoolScheduleEvents()
    {
        foreach (var entry in Events.Where(entry => entry.Id.StartsWith("SCHOOL-", StringComparison.Ordinal)).ToArray())
            Events.Remove(entry);

        foreach (var record in SchoolClassesViewModel.ScheduleRecords)
        {
            if (!record.IsActive ||
                !record.Teachers.Any(teacher => teacher.StartsWith(PreviewTeacherName, StringComparison.OrdinalIgnoreCase)))
                continue;

            foreach (var (dayName, dayOfWeek) in SchoolWeekDays)
            {
                if (!record.ScheduleDays.Contains(dayName, StringComparison.OrdinalIgnoreCase))
                    continue;

                var day = _weekStart.AddDays(((int)dayOfWeek + 6) % 7);
                Events.Add(new(
                    $"SCHOOL-{record.Id}-{day:yyyyMMdd}",
                    record.Name,
                    "Giảng dạy",
                    day,
                    record.ScheduleTime,
                    string.IsNullOrWhiteSpace(record.ScheduleLocation) ? "Chưa xếp phòng" : record.ScheduleLocation,
                    record.Name));
            }
        }
    }

    private static readonly (string Name, DayOfWeek Day)[] SchoolWeekDays =
    [
        ("Thứ 2", DayOfWeek.Monday),
        ("Thứ 3", DayOfWeek.Tuesday),
        ("Thứ 4", DayOfWeek.Wednesday),
        ("Thứ 5", DayOfWeek.Thursday),
        ("Thứ 6", DayOfWeek.Friday),
        ("Thứ 7", DayOfWeek.Saturday),
        ("Chủ nhật", DayOfWeek.Sunday)
    ];

    private void SetSelectedDate(DateTime date)
    {
        _selectedDate = date.Date;
        foreach (var day in WeekDays)
            day.IsSelected = day.Date.Date == _selectedDate;
        OnPropertyChanged(nameof(SelectedDateLabel));
        OnPropertyChanged(nameof(SelectedDayEvents));
        OnPropertyChanged(nameof(HasNoSelectedDayEvents));
    }

    private void BuildWeekDays()
    {
        WeekDays.Clear();
        for (var index = 0; index < 7; index++)
        {
            var day = new TeacherCalendarDay(_weekStart.AddDays(index))
            {
                IsSelected = _weekStart.AddDays(index).Date == _selectedDate.Date
            };
            WeekDays.Add(day);
        }
    }

    private void OpenCreateEvent()
    {
        NewEventTitle = string.Empty;
        NewEventType = ScheduleTypes[0];
        NewEventDate = _selectedDate;
        NewEventTime = "14:00";
        NewEventLocation = string.Empty;
        NewEventContext = string.Empty;
        IsCreateDialogOpen = true;
        StatusMessage = string.Empty;
    }

    private void CreateEvent()
    {
        var title = NewEventTitle.Trim();
        if (title.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên lịch trình.";
            return;
        }
        if (NewEventDate is null)
        {
            StatusMessage = "Vui lòng chọn ngày.";
            return;
        }
        if (!TimeSpan.TryParse(NewEventTime, out _))
        {
            StatusMessage = "Giờ bắt đầu không hợp lệ. Hãy nhập theo dạng HH:mm.";
            return;
        }

        var date = NewEventDate.Value.Date;
        Events.Add(new(
            $"EVENT-{_nextEventId++:000}",
            title,
            NewEventType,
            date,
            NewEventTime.Trim(),
            string.IsNullOrWhiteSpace(NewEventLocation) ? "Chưa xếp phòng" : NewEventLocation.Trim(),
            NewEventContext.Trim()));

        if (GetMonday(date) != _weekStart)
        {
            _weekStart = GetMonday(date);
            OnPropertyChanged(nameof(WeekLabel));
            BuildWeekDays();
        }
        SetSelectedDate(date);
        IsCreateDialogOpen = false;
        StatusMessage = $"Đã thêm lịch “{title}” trong bản xem trước.";
    }

    private void RemoveEvent(object? parameter)
    {
        if (parameter is not TeacherScheduleEntry scheduleEvent || !Events.Remove(scheduleEvent))
            throw new ArgumentException("Lịch trình cần xóa không hợp lệ.", nameof(parameter));

        StatusMessage = $"Đã xóa lịch “{scheduleEvent.Title}” khỏi bản xem trước.";
        OnPropertyChanged(nameof(SelectedDayEvents));
    }

    private static DateTime GetMonday(DateTime date) =>
        date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}

public sealed class TeacherAssessmentManagementViewModel : ViewModelBase
{
    private TeacherAssessment? _selectedAssessment;
    private TeacherAssessmentSubmission? _selectedSubmission;
    private bool _isDetailsOpen;
    private bool _isCreateDialogOpen;
    private bool _isEditingAssessment;
    private string _newAssessmentTitle = string.Empty;
    private string _newAssessmentDuration = "45";
    private string _newAssessmentClass = string.Empty;
    private DateTime? _newAssessmentDueDate;
    private string _editAssessmentTitle = string.Empty;
    private string _editAssessmentDuration = string.Empty;
    private string _editAssessmentDueDate = string.Empty;
    private string _gradeScore = string.Empty;
    private string _statusMessage = string.Empty;
    private int _nextAssessmentId = 4;

    public TeacherAssessmentManagementViewModel()
    {
        ClassNames = ["Lập trình .NET", "UI/UX căn bản", "Phân tích dữ liệu"];
        Assessments =
        [
            new("ASSESS-001", "Kiểm tra giữa kỳ .NET", "Lập trình .NET", 45, "30/11/2026", "Đang mở",
            [
                new("Câu 1: kiểu dữ liệu nguyên", ["int", "string", "bool", "char"], 2m),
                new("Câu 2: truy vấn LINQ", ["Where", "Select", "OrderBy", "All"], 3m)
            ],
            [
                new("Nguyễn Minh Anh", "03/12/2026 · 09:15", null, "Chờ chấm",
                [
                    new("Câu 1: kiểu dữ liệu nguyên", "int"),
                    new("Câu 2: truy vấn LINQ", "Where")
                ]),
                new("Trần Quốc Bảo", "03/12/2026 · 10:02", 8.5m, "Đã chấm",
                [
                    new("Câu 1: kiểu dữ liệu nguyên", "int"),
                    new("Câu 2: truy vấn LINQ", "OrderBy")
                ])
            ]),
            new("ASSESS-002", "Bài thực hành LINQ", "Lập trình .NET", 60, "05/12/2026", "Đang mở",
            [
                new("Lọc các đơn hàng còn hiệu lực.", ["Where", "Join", "Select", "GroupBy"], 5m),
                new("Sắp xếp danh sách theo ngày tạo.", ["Select", "OrderBy", "Any", "Count"], 5m)
            ],
            [
                new("Lê Thu Hà", "02/12/2026 · 16:40", null, "Chờ chấm",
                [
                    new("Lọc các đơn hàng còn hiệu lực.", "Where"),
                    new("Sắp xếp danh sách theo ngày tạo.", "OrderBy")
                ])
            ]),
            new("ASSESS-003", "Prototype cuối kỳ", "UI/UX căn bản", 90, "12/12/2026", "Bản nháp",
                Array.Empty<TeacherAssessmentQuestion>(),
                Array.Empty<TeacherAssessmentSubmission>())
        ];
        Reviews =
        [
            new("Trần Minh", "C#", "Cơ bản", "Trung cấp", "Hoàn thành bài thực hành và dự án .NET.", "1 giờ trước", "Đang chờ"),
            new("Lê Thu Hà", "Thiết kế UI/UX", "Cơ bản", "Trung cấp", "Đã bổ sung portfolio thiết kế.", "Hôm nay", "Đang chờ"),
            new("Phạm Quốc Bảo", "Python", "Trung cấp", "Nâng cao", "Đề nghị đánh giá lại sau khóa học.", "Hôm qua", "Đang chờ")
        ];
        _newAssessmentClass = ClassNames[0];
        _newAssessmentDueDate = DateTime.Today.AddDays(7);

        OpenCreateAssessmentCommand = new RelayCommand(_ => OpenCreateAssessment());
        CloseCreateAssessmentCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
        CreateAssessmentCommand = new RelayCommand(_ => CreateAssessment());
        OpenAssessmentDetailsCommand = new RelayCommand(OpenAssessmentDetails);
        CloseAssessmentDetailsCommand = new RelayCommand(_ => IsDetailsOpen = false);
        BeginEditAssessmentCommand = new RelayCommand(_ => BeginEditAssessment(), _ => SelectedAssessment is not null && !IsEditingAssessment);
        SaveAssessmentCommand = new RelayCommand(_ => SaveAssessment(), _ => SelectedAssessment is not null && IsEditingAssessment);
        CancelEditAssessmentCommand = new RelayCommand(_ => CancelEditAssessment(), _ => IsEditingAssessment);
        ToggleAssessmentStatusCommand = new RelayCommand(_ => ToggleAssessmentStatus(), _ => SelectedAssessment is not null && !IsEditingAssessment);
        DeleteAssessmentCommand = new RelayCommand(_ => DeleteAssessment(), _ => SelectedAssessment is not null && !IsEditingAssessment);
        GradeSelectedSubmissionCommand = new RelayCommand(_ => GradeSelectedSubmission(), _ => CanGradeSelectedSubmission);
        ApproveSkillReviewCommand = new RelayCommand(ApproveSkillReview, CanUpdateSkillReview);
        DismissSkillReviewCommand = new RelayCommand(DismissSkillReview, CanUpdateSkillReview);
    }

    public ObservableCollection<TeacherAssessment> Assessments { get; }
    public ObservableCollection<TeacherSkillReview> Reviews { get; }
    public ObservableCollection<string> ClassNames { get; }
    public RelayCommand OpenCreateAssessmentCommand { get; }
    public RelayCommand CloseCreateAssessmentCommand { get; }
    public RelayCommand CreateAssessmentCommand { get; }
    public RelayCommand OpenAssessmentDetailsCommand { get; }
    public RelayCommand CloseAssessmentDetailsCommand { get; }
    public RelayCommand BeginEditAssessmentCommand { get; }
    public RelayCommand SaveAssessmentCommand { get; }
    public RelayCommand CancelEditAssessmentCommand { get; }
    public RelayCommand ToggleAssessmentStatusCommand { get; }
    public RelayCommand DeleteAssessmentCommand { get; }
    public RelayCommand GradeSelectedSubmissionCommand { get; }
    public RelayCommand ApproveSkillReviewCommand { get; }
    public RelayCommand DismissSkillReviewCommand { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · THAY ĐỔI CHỈ LƯU TRONG PHIÊN XEM TRƯỚC";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public TeacherAssessment? SelectedAssessment
    {
        get => _selectedAssessment;
        private set
        {
            if (!SetProperty(ref _selectedAssessment, value))
                return;
            OnPropertyChanged(nameof(HasSelectedAssessment));
            OnPropertyChanged(nameof(HasQuestions));
            OnPropertyChanged(nameof(HasNoQuestions));
            OnPropertyChanged(nameof(HasSubmissions));
            OnPropertyChanged(nameof(HasNoSubmissions));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public TeacherAssessmentSubmission? SelectedSubmission
    {
        get => _selectedSubmission;
        set
        {
            if (!SetProperty(ref _selectedSubmission, value))
                return;
            GradeScore = value?.Score?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            OnPropertyChanged(nameof(HasSelectedSubmission));
            OnPropertyChanged(nameof(HasNoSelectedSubmission));
            OnPropertyChanged(nameof(HasAnswers));
            OnPropertyChanged(nameof(HasNoAnswers));
            OnPropertyChanged(nameof(CanGradeSelectedSubmission));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool HasSelectedAssessment => SelectedAssessment is not null;
    public bool HasNoAssessments => Assessments.Count == 0;
    public bool HasQuestions => SelectedAssessment?.Questions.Count > 0;
    public bool HasNoQuestions => !HasQuestions;
    public bool HasSubmissions => SelectedAssessment?.Submissions.Count > 0;
    public bool HasNoSubmissions => !HasSubmissions;
    public bool HasSelectedSubmission => SelectedSubmission is not null;
    public bool HasNoSelectedSubmission => !HasSelectedSubmission;
    public bool HasAnswers => SelectedSubmission?.Answers.Count > 0;
    public bool HasNoAnswers => !HasAnswers;
    public bool CanGradeSelectedSubmission => SelectedSubmission is { IsGraded: false };

    public bool IsDetailsOpen
    {
        get => _isDetailsOpen;
        private set => SetProperty(ref _isDetailsOpen, value);
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set => SetProperty(ref _isCreateDialogOpen, value);
    }

    public bool IsEditingAssessment
    {
        get => _isEditingAssessment;
        private set
        {
            if (!SetProperty(ref _isEditingAssessment, value))
                return;
            OnPropertyChanged(nameof(IsNotEditingAssessment));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsNotEditingAssessment => !IsEditingAssessment;

    public string NewAssessmentTitle
    {
        get => _newAssessmentTitle;
        set => SetProperty(ref _newAssessmentTitle, value);
    }

    public string NewAssessmentDuration
    {
        get => _newAssessmentDuration;
        set => SetProperty(ref _newAssessmentDuration, value);
    }

    public string NewAssessmentClass
    {
        get => _newAssessmentClass;
        set => SetProperty(ref _newAssessmentClass, value);
    }

    public DateTime? NewAssessmentDueDate
    {
        get => _newAssessmentDueDate;
        set => SetProperty(ref _newAssessmentDueDate, value);
    }

    public string EditAssessmentTitle
    {
        get => _editAssessmentTitle;
        set => SetProperty(ref _editAssessmentTitle, value);
    }

    public string EditAssessmentDuration
    {
        get => _editAssessmentDuration;
        set => SetProperty(ref _editAssessmentDuration, value);
    }

    public string EditAssessmentDueDate
    {
        get => _editAssessmentDueDate;
        set => SetProperty(ref _editAssessmentDueDate, value);
    }

    public string GradeScore
    {
        get => _gradeScore;
        set => SetProperty(ref _gradeScore, value);
    }

    private void OpenCreateAssessment()
    {
        NewAssessmentTitle = string.Empty;
        NewAssessmentDuration = "45";
        NewAssessmentClass = ClassNames[0];
        NewAssessmentDueDate = DateTime.Today.AddDays(7);
        IsCreateDialogOpen = true;
        StatusMessage = string.Empty;
    }

    private void CreateAssessment()
    {
        var title = NewAssessmentTitle.Trim();
        if (title.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên bài đánh giá.";
            return;
        }
        if (!int.TryParse(NewAssessmentDuration, out var duration) || duration <= 0)
        {
            StatusMessage = "Thời lượng phải là số phút lớn hơn 0.";
            return;
        }
        if (NewAssessmentDueDate is null)
        {
            StatusMessage = "Vui lòng chọn hạn hoàn thành.";
            return;
        }

        var assessment = new TeacherAssessment(
            $"ASSESS-{_nextAssessmentId++:000}",
            title,
            NewAssessmentClass,
            duration,
            NewAssessmentDueDate.Value.ToString("dd/MM/yyyy"),
            "Bản nháp",
            Array.Empty<TeacherAssessmentQuestion>(),
            Array.Empty<TeacherAssessmentSubmission>());
        Assessments.Insert(0, assessment);
        OnPropertyChanged(nameof(HasNoAssessments));
        IsCreateDialogOpen = false;
        StatusMessage = $"Đã tạo bài “{title}” trong bản xem trước.";
    }

    private void OpenAssessmentDetails(object? parameter)
    {
        if (parameter is not TeacherAssessment assessment || !Assessments.Contains(assessment))
            throw new ArgumentException("Bài đánh giá cần xem chi tiết không hợp lệ.", nameof(parameter));

        SelectedAssessment = assessment;
        SelectedSubmission = assessment.Submissions.FirstOrDefault();
        IsEditingAssessment = false;
        IsDetailsOpen = true;
        StatusMessage = string.Empty;
    }

    private void BeginEditAssessment()
    {
        if (SelectedAssessment is null)
            return;
        EditAssessmentTitle = SelectedAssessment.Title;
        EditAssessmentDuration = SelectedAssessment.DurationMinutes.ToString(CultureInfo.InvariantCulture);
        EditAssessmentDueDate = SelectedAssessment.DueDate;
        IsEditingAssessment = true;
        StatusMessage = string.Empty;
    }

    private void SaveAssessment()
    {
        if (SelectedAssessment is null)
            return;
        var title = EditAssessmentTitle.Trim();
        if (title.Length == 0)
        {
            StatusMessage = "Tên bài đánh giá không được để trống.";
            return;
        }
        if (!int.TryParse(EditAssessmentDuration, out var duration) || duration <= 0)
        {
            StatusMessage = "Thời lượng phải là số phút lớn hơn 0.";
            return;
        }
        if (!DateTime.TryParseExact(EditAssessmentDueDate, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
        {
            StatusMessage = "Hạn hoàn thành cần đúng định dạng dd/MM/yyyy.";
            return;
        }

        SelectedAssessment.Title = title;
        SelectedAssessment.DurationMinutes = duration;
        SelectedAssessment.DueDate = EditAssessmentDueDate.Trim();
        IsEditingAssessment = false;
        StatusMessage = $"Đã cập nhật bài “{title}” trong bản xem trước.";
    }

    private void CancelEditAssessment()
    {
        if (SelectedAssessment is not null)
        {
            EditAssessmentTitle = SelectedAssessment.Title;
            EditAssessmentDuration = SelectedAssessment.DurationMinutes.ToString(CultureInfo.InvariantCulture);
            EditAssessmentDueDate = SelectedAssessment.DueDate;
        }
        IsEditingAssessment = false;
        StatusMessage = "Đã hủy chỉnh sửa bài đánh giá.";
    }

    private void ToggleAssessmentStatus()
    {
        if (SelectedAssessment is null)
            return;

        SelectedAssessment.Status = SelectedAssessment.Status switch
        {
            "Đang mở" => "Tạm đóng",
            _ => "Đang mở"
        };
        StatusMessage = $"Đã cập nhật trạng thái bài “{SelectedAssessment.Title}” trong bản xem trước.";
    }

    private void DeleteAssessment()
    {
        if (SelectedAssessment is null)
            return;
        var deleted = SelectedAssessment;
        Assessments.Remove(deleted);
        OnPropertyChanged(nameof(HasNoAssessments));
        SelectedAssessment = null;
        SelectedSubmission = null;
        IsDetailsOpen = false;
        StatusMessage = $"Đã xóa bài “{deleted.Title}” khỏi bản xem trước.";
    }

    private void GradeSelectedSubmission()
    {
        if (SelectedSubmission is null)
            return;
        if (!decimal.TryParse(GradeScore, NumberStyles.Number, CultureInfo.InvariantCulture, out var score) ||
            score is < 0 or > 10)
        {
            StatusMessage = "Điểm cần nằm trong khoảng 0 đến 10.";
            return;
        }

        SelectedSubmission.Score = score;
        SelectedSubmission.Status = "Đã chấm";
        StatusMessage = $"Đã lưu điểm {score:0.##} cho {SelectedSubmission.StudentName} trong bản xem trước.";
        OnPropertyChanged(nameof(CanGradeSelectedSubmission));
        CommandManager.InvalidateRequerySuggested();
    }

    private bool CanUpdateSkillReview(object? parameter) =>
        parameter is TeacherSkillReview review && review.IsPending;

    private void ApproveSkillReview(object? parameter) =>
        UpdateSkillReview(parameter, "Đã duyệt");

    private void DismissSkillReview(object? parameter) =>
        UpdateSkillReview(parameter, "Đã từ chối");

    private void UpdateSkillReview(object? parameter, string status)
    {
        if (parameter is not TeacherSkillReview review || !Reviews.Contains(review))
            throw new ArgumentException("Yêu cầu đánh giá kỹ năng không hợp lệ.", nameof(parameter));
        if (!review.IsPending)
            return;

        review.Status = status;
        OnPropertyChanged(nameof(Reviews));
        StatusMessage = $"Đã cập nhật yêu cầu kỹ năng của {review.StudentName} trong bản xem trước.";
        CommandManager.InvalidateRequerySuggested();
    }
}
