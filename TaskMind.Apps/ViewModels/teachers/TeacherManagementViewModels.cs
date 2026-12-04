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
    private const string CurrentTeacherName = TeacherDashboardViewModel.PreviewTeacherName;
    private readonly ObservableCollection<SchoolManagementRecord> _schoolRecords;
    private readonly HashSet<SchoolManagementRecord> _observedSchoolRecords = [];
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
        Classes = [];
        Classes.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasClasses));
            OnPropertyChanged(nameof(HasNoClasses));
        };
        _schoolRecords = SchoolClassesViewModel.ScheduleRecords;
        _schoolRecords.CollectionChanged += (_, _) => RefreshSchoolClasses();
        RefreshSchoolClasses();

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
    public string DataNotice => "LỚP, HỌC VIÊN, ĐÁNH GIÁ VÀ LỊCH ĐƯỢC ĐỒNG BỘ TỪ QUẢN TRỊ NHÀ TRƯỜNG · BẢN XEM TRƯỚC";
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

        var newClass = new SchoolManagementRecord(
            $"CLASS-{_nextClassId++:000}",
            name,
            NewClassDetail.Trim(),
            teachers: [$"{CurrentTeacherName} · Giảng viên phụ trách"]);
        _schoolRecords.Insert(0, newClass);
        NewClassName = string.Empty;
        NewClassDetail = string.Empty;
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
        if (deleted.SchoolRecord is not null)
            _schoolRecords.Remove(deleted.SchoolRecord);
        else
            Classes.Remove(deleted);
        if (ReferenceEquals(SelectedClass, deleted))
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

    private void RefreshSchoolClasses()
    {
        foreach (var record in _observedSchoolRecords.Where(record => !_schoolRecords.Contains(record)).ToArray())
        {
            record.PropertyChanged -= OnSchoolRecordChanged;
            _observedSchoolRecords.Remove(record);
        }

        foreach (var record in _schoolRecords)
        {
            if (_observedSchoolRecords.Add(record))
                record.PropertyChanged += OnSchoolRecordChanged;
        }

        var assignedRecords = _schoolRecords
            .Where(record => record.Teachers.Any(teacher =>
                teacher.StartsWith(CurrentTeacherName, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        var assignedClasses = assignedRecords
            .Select(record => Classes.FirstOrDefault(teacherClass =>
                    ReferenceEquals(teacherClass.SchoolRecord, record))
                ?? new TeacherClass(record))
            .ToArray();
        var localClasses = Classes.Where(teacherClass => teacherClass.SchoolRecord is null).ToArray();

        Classes.Clear();
        foreach (var teacherClass in assignedClasses.Concat(localClasses))
            Classes.Add(teacherClass);

        if (SelectedClass is not null && !Classes.Contains(SelectedClass))
        {
            SelectedClass = null;
            IsDetailsOpen = false;
        }
    }

    private void OnSchoolRecordChanged(object? sender, PropertyChangedEventArgs e) =>
        RefreshSchoolClasses();
}

public sealed class TeacherScheduleViewModel : ViewModelBase
{
    private const string PreviewTeacherName = TeacherDashboardViewModel.PreviewTeacherName;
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
    private const string CurrentTeacherName = TeacherDashboardViewModel.PreviewTeacherName;
    private readonly ObservableCollection<SchoolManagementRecord> _schoolClasses;
    private readonly HashSet<SchoolManagementRecord> _observedSchoolClasses = [];
    private TeacherAssessment? _selectedAssessment;
    private TeacherAssessmentSubmission? _selectedSubmission;
    private bool _isDetailsOpen;
    private bool _isCreateDialogOpen;
    private bool _isAssignDialogOpen;
    private bool _isEditingAssessment;
    private string _newAssessmentTitle = string.Empty;
    private string _newAssessmentDuration = "45";
    private string _newQuestionPrompt = string.Empty;
    private string _newQuestionType = "Tệp mã nguồn";
    private string _newQuestionOptions = string.Empty;
    private string _newQuestionPoints = "10";
    private string _assignmentClass = string.Empty;
    private DateTime? _assignmentDueDate;
    private TeacherAssessment? _observedAssessment;
    private TeacherProjectTopic? _selectedProjectTopic;
    private string _newProjectTitle = string.Empty;
    private string _newProjectDescription = string.Empty;
    private string _newProjectClass = string.Empty;
    private string _newProjectMaxTeamSize = "4";
    private DateTime? _newProjectDueDate;
    private string _editAssessmentTitle = string.Empty;
    private string _editAssessmentDuration = string.Empty;
    private string _editAssessmentDueDate = string.Empty;
    private string _gradeScore = string.Empty;
    private string _statusMessage = string.Empty;
    private int _nextAssessmentId = 4;

    public TeacherAssessmentManagementViewModel()
    {
        _schoolClasses = SchoolClassesViewModel.ScheduleRecords;
        ClassNames = [];
        _schoolClasses.CollectionChanged += (_, _) => RefreshAssignedClassNames();
        RefreshAssignedClassNames();
        Assessments = TeacherAssessmentStore.AssignedAssessments;
        BankAssessments = TeacherAssessmentStore.BankAssessments;
        TeacherAssessment[] demoAssessments =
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
            ])
        ];
        if (Assessments.Count == 0)
        {
            foreach (var assessment in demoAssessments)
                Assessments.Add(assessment);
        }
        _nextAssessmentId = GetNextAssessmentId();
        Reviews =
        [
            new("Trần Minh", "C#", "Cơ bản", "Trung cấp", "Hoàn thành bài thực hành và dự án .NET.", "1 giờ trước", "Đang chờ"),
            new("Lê Thu Hà", "Thiết kế UI/UX", "Cơ bản", "Trung cấp", "Đã bổ sung portfolio thiết kế.", "Hôm nay", "Đang chờ"),
            new("Phạm Quốc Bảo", "Python", "Trung cấp", "Nâng cao", "Đề nghị đánh giá lại sau khóa học.", "Hôm qua", "Đang chờ")
        ];
        NewQuestions = [];
        ProjectTopics = new ObservableCollection<TeacherProjectTopic>(
            TeacherProjectTopicStore.Topics.Where(IsOwnedProjectTopic));
        _newProjectClass = ClassNames.FirstOrDefault() ?? string.Empty;
        _newProjectDueDate = DateTime.Today.AddDays(30);
        NewQuestions.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(DisplayedQuestions));
            OnPropertyChanged(nameof(HasQuestions));
            OnPropertyChanged(nameof(HasNoQuestions));
        };
        QuestionTypes = ["Trắc nghiệm", "Đúng / Sai", "Tự luận", "Tệp mã nguồn"];
        _assignmentClass = ClassNames.FirstOrDefault() ?? string.Empty;
        _assignmentDueDate = DateTime.Today.AddDays(7);
        Assessments.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoAssessments));
        BankAssessments.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoBankAssessments));
        ClassNames.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(CanAssignSelectedAssessment));
            if (!ClassNames.Contains(NewProjectClass))
                NewProjectClass = ClassNames.FirstOrDefault() ?? string.Empty;
            CommandManager.InvalidateRequerySuggested();
        };
        TeacherProjectTopicStore.Topics.CollectionChanged += OnProjectTopicsChanged;
        SelectedProjectTopic = ProjectTopics.FirstOrDefault();

        OpenCreateAssessmentCommand = new RelayCommand(_ => OpenCreateAssessment());
        CloseCreateAssessmentCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
        CreateAssessmentCommand = new RelayCommand(_ => CreateAssessment());
        AddQuestionCommand = new RelayCommand(_ => AddQuestion());
        RemoveQuestionCommand = new RelayCommand(RemoveQuestion);
        AddQuestionToSelectedAssessmentCommand = new RelayCommand(_ => AddQuestionToSelectedAssessment(),
            _ => CanEditQuestionContent);
        RemoveAssessmentQuestionCommand = new RelayCommand(RemoveAssessmentQuestion,
            _ => CanEditQuestionContent);
        OpenAssignAssessmentCommand = new RelayCommand(OpenAssignAssessment, _ => CanAssignSelectedAssessment);
        CloseAssignAssessmentCommand = new RelayCommand(_ => IsAssignDialogOpen = false);
        AssignAssessmentCommand = new RelayCommand(_ => AssignAssessment());
        CreateProjectTopicCommand = new RelayCommand(_ => CreateProjectTopic());
        ApproveProjectTeamCommand = new RelayCommand(parameter => ReviewProjectTeam(parameter, "Approve"));
        RejectProjectTeamCommand = new RelayCommand(parameter => ReviewProjectTeam(parameter, "Reject"));
        ToggleProjectTopicCommand = new RelayCommand(ToggleProjectTopic);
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
    public ObservableCollection<TeacherAssessment> BankAssessments { get; }
    public ObservableCollection<TeacherSkillReview> Reviews { get; }
    public ObservableCollection<string> ClassNames { get; }
    public ObservableCollection<string> QuestionTypes { get; }
    public ObservableCollection<TeacherAssessmentQuestion> NewQuestions { get; }
    public ObservableCollection<TeacherProjectTopic> ProjectTopics { get; }
    public RelayCommand OpenCreateAssessmentCommand { get; }
    public RelayCommand CloseCreateAssessmentCommand { get; }
    public RelayCommand CreateAssessmentCommand { get; }
    public RelayCommand AddQuestionCommand { get; }
    public RelayCommand RemoveQuestionCommand { get; }
    public RelayCommand AddQuestionToSelectedAssessmentCommand { get; }
    public RelayCommand RemoveAssessmentQuestionCommand { get; }
    public RelayCommand OpenAssignAssessmentCommand { get; }
    public RelayCommand CloseAssignAssessmentCommand { get; }
    public RelayCommand AssignAssessmentCommand { get; }
    public RelayCommand CreateProjectTopicCommand { get; }
    public RelayCommand ApproveProjectTeamCommand { get; }
    public RelayCommand RejectProjectTeamCommand { get; }
    public RelayCommand ToggleProjectTopicCommand { get; }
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
    public string DataNotice => "NGÂN HÀNG BÀI KIỂM CỦA GIẢNG VIÊN · CHỈ GIAO VÀO LỚP ĐƯỢC PHÂN CÔNG · DỮ LIỆU XEM TRƯỚC";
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

    public string NewQuestionPrompt
    {
        get => _newQuestionPrompt;
        set => SetProperty(ref _newQuestionPrompt, value);
    }

    public string NewQuestionType
    {
        get => _newQuestionType;
        set => SetProperty(ref _newQuestionType, value);
    }

    public string NewQuestionOptions
    {
        get => _newQuestionOptions;
        set => SetProperty(ref _newQuestionOptions, value);
    }

    public string NewQuestionPoints
    {
        get => _newQuestionPoints;
        set => SetProperty(ref _newQuestionPoints, value);
    }

    public string AssignmentClass
    {
        get => _assignmentClass;
        set => SetProperty(ref _assignmentClass, value);
    }

    public DateTime? AssignmentDueDate
    {
        get => _assignmentDueDate;
        set => SetProperty(ref _assignmentDueDate, value);
    }

    public string NewProjectTitle { get => _newProjectTitle; set => SetProperty(ref _newProjectTitle, value); }
    public string NewProjectDescription { get => _newProjectDescription; set => SetProperty(ref _newProjectDescription, value); }
    public string NewProjectClass
    {
        get => _newProjectClass;
        set => SetProperty(ref _newProjectClass, value);
    }
    public string NewProjectMaxTeamSize { get => _newProjectMaxTeamSize; set => SetProperty(ref _newProjectMaxTeamSize, value); }
    public DateTime? NewProjectDueDate { get => _newProjectDueDate; set => SetProperty(ref _newProjectDueDate, value); }
    public TeacherProjectTopic? SelectedProjectTopic
    {
        get => _selectedProjectTopic;
        set
        {
            if (SetProperty(ref _selectedProjectTopic, value))
            {
                OnPropertyChanged(nameof(HasSelectedProjectTopic));
                OnPropertyChanged(nameof(SelectedProjectHasTeams));
            }
        }
    }
    public bool HasProjectTopics => ProjectTopics.Count > 0;
    public bool HasNoProjectTopics => !HasProjectTopics;
    public bool HasSelectedProjectTopic => SelectedProjectTopic is not null;
    public bool SelectedProjectHasTeams => SelectedProjectTopic?.Teams.Count > 0;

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
            if (_observedAssessment is not null)
                _observedAssessment.Submissions.CollectionChanged -= OnSelectedSubmissionsChanged;
            _observedAssessment = value;
            if (_observedAssessment is not null)
                _observedAssessment.Submissions.CollectionChanged += OnSelectedSubmissionsChanged;
            OnPropertyChanged(nameof(HasSelectedAssessment));
            OnPropertyChanged(nameof(HasQuestions));
            OnPropertyChanged(nameof(HasNoQuestions));
            OnPropertyChanged(nameof(DisplayedQuestions));
            OnPropertyChanged(nameof(HasSubmissions));
            OnPropertyChanged(nameof(HasNoSubmissions));
            OnPropertyChanged(nameof(HasNoSelectedSubmission));
            OnPropertyChanged(nameof(IsSelectedAssessmentInBank));
            OnPropertyChanged(nameof(IsSelectedAssessmentAssigned));
            OnPropertyChanged(nameof(CanAssignSelectedAssessment));
            OnPropertyChanged(nameof(CanEditQuestionContent));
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
    public bool IsSelectedAssessmentInBank => SelectedAssessment is { IsAssigned: false };
    public bool IsSelectedAssessmentAssigned => SelectedAssessment?.IsAssigned == true;
    public bool HasNoAssessments => Assessments.Count == 0;
    public bool HasNoBankAssessments => BankAssessments.Count == 0;
    public ObservableCollection<TeacherAssessmentQuestion> DisplayedQuestions =>
        CanEditQuestionContent ? NewQuestions : SelectedAssessment?.Questions ?? NewQuestions;
    public bool HasQuestions => DisplayedQuestions.Count > 0;
    public bool HasNoQuestions => !HasQuestions;
    public bool HasSubmissions => SelectedAssessment?.Submissions.Count > 0;
    public bool HasNoSubmissions => !HasSubmissions;
    public bool HasSelectedSubmission => SelectedSubmission is not null;
    public bool HasNoSelectedSubmission => HasSubmissions && !HasSelectedSubmission;
    public bool HasAnswers => SelectedSubmission?.Answers.Count > 0;
    public bool HasNoAnswers => !HasAnswers;
    public bool CanGradeSelectedSubmission =>
        SelectedSubmission is { IsGraded: false } submission && submission.Status != "Chưa nộp";
    public bool CanAssignSelectedAssessment =>
        SelectedAssessment is { IsAssigned: false, Questions.Count: > 0 } &&
        ClassNames.Count > 0;
    public bool CanEditQuestionContent => SelectedAssessment is { IsAssigned: false } && IsEditingAssessment;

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

    public bool IsAssignDialogOpen
    {
        get => _isAssignDialogOpen;
        private set => SetProperty(ref _isAssignDialogOpen, value);
    }

    public bool IsEditingAssessment
    {
        get => _isEditingAssessment;
        private set
        {
            if (!SetProperty(ref _isEditingAssessment, value))
                return;
            OnPropertyChanged(nameof(IsNotEditingAssessment));
            OnPropertyChanged(nameof(CanEditQuestionContent));
            OnPropertyChanged(nameof(DisplayedQuestions));
            OnPropertyChanged(nameof(HasQuestions));
            OnPropertyChanged(nameof(HasNoQuestions));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsNotEditingAssessment => !IsEditingAssessment;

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
        NewQuestions.Clear();
        NewQuestionPrompt = string.Empty;
        NewQuestionType = QuestionTypes.Last();
        NewQuestionOptions = string.Empty;
        NewQuestionPoints = "10";
        IsCreateDialogOpen = true;
        StatusMessage = string.Empty;
    }

    private void RefreshAssignedClassNames()
    {
        foreach (var record in _observedSchoolClasses.Where(record => !_schoolClasses.Contains(record)).ToArray())
        {
            record.PropertyChanged -= OnAssignedClassChanged;
            record.Teachers.CollectionChanged -= OnAssignedTeachersChanged;
            _observedSchoolClasses.Remove(record);
        }

        foreach (var record in _schoolClasses)
        {
            if (!_observedSchoolClasses.Add(record))
                continue;
            record.PropertyChanged += OnAssignedClassChanged;
            record.Teachers.CollectionChanged += OnAssignedTeachersChanged;
        }

        var current = AssignmentClass;
        var classNames = _schoolClasses
            .Where(record => record.IsActive && record.Teachers.Any(teacher =>
                teacher.StartsWith(CurrentTeacherName, StringComparison.OrdinalIgnoreCase)))
            .Select(record => record.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
        ClassNames.Clear();
        foreach (var className in classNames)
            ClassNames.Add(className);

        AssignmentClass = ClassNames.Contains(current)
            ? current
            : ClassNames.FirstOrDefault() ?? string.Empty;
        OnPropertyChanged(nameof(CanAssignSelectedAssessment));
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnAssignedClassChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(SchoolManagementRecord.IsActive) or nameof(SchoolManagementRecord.Name))
            RefreshAssignedClassNames();
    }

    private void OnAssignedTeachersChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args) =>
        RefreshAssignedClassNames();

    private bool IsOwnedProjectTopic(TeacherProjectTopic topic) =>
        string.Equals(topic.TeacherName, CurrentTeacherName, StringComparison.OrdinalIgnoreCase);

    private void OnProjectTopicsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args)
    {
        if (args.NewItems is not null)
        {
            foreach (TeacherProjectTopic topic in args.NewItems)
            {
                if (IsOwnedProjectTopic(topic) && !ProjectTopics.Contains(topic))
                    ProjectTopics.Add(topic);
            }
        }
        if (args.OldItems is not null)
        {
            foreach (TeacherProjectTopic topic in args.OldItems)
            {
                if (ProjectTopics.Contains(topic))
                    ProjectTopics.Remove(topic);
            }
        }
        SelectedProjectTopic ??= ProjectTopics.FirstOrDefault();
        OnPropertyChanged(nameof(HasProjectTopics));
        OnPropertyChanged(nameof(HasNoProjectTopics));
    }

    private void CreateProjectTopic()
    {
        var title = NewProjectTitle.Trim();
        var description = NewProjectDescription.Trim();
        if (title.Length == 0 || description.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên đề tài và yêu cầu/nội dung dự án.";
            return;
        }
        if (!int.TryParse(NewProjectMaxTeamSize, out var maxTeamSize) || maxTeamSize < 1)
        {
            StatusMessage = "Số thành viên tối đa phải là số nguyên lớn hơn 0.";
            return;
        }
        if (NewProjectDueDate is null || NewProjectDueDate.Value.Date < DateTime.Today)
        {
            StatusMessage = "Chọn hạn trình bày hôm nay hoặc một ngày trong tương lai.";
            return;
        }

        var classRecord = _schoolClasses.FirstOrDefault(record =>
            record.IsActive &&
            record.Name.Equals(NewProjectClass, StringComparison.OrdinalIgnoreCase) &&
            record.Teachers.Any(teacher => teacher.StartsWith(CurrentTeacherName, StringComparison.OrdinalIgnoreCase)));
        if (classRecord is null)
        {
            StatusMessage = "Chỉ có thể tạo đề tài cho lớp đang hoạt động được phân công cho bạn.";
            return;
        }
        if (maxTeamSize > classRecord.Students.Count)
        {
            StatusMessage = $"Lớp hiện có {classRecord.Students.Count} học viên; giới hạn nhóm không thể vượt quá sĩ số lớp.";
            return;
        }

        var topic = new TeacherProjectTopic(
            $"PROJECT-{Guid.NewGuid():N}",
            title,
            description,
            classRecord.Name,
            CurrentTeacherName,
            maxTeamSize,
            NewProjectDueDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        TeacherProjectTopicStore.Topics.Add(topic);
        SelectedProjectTopic = topic;
        NewProjectTitle = string.Empty;
        NewProjectDescription = string.Empty;
        StatusMessage = $"Đã tạo đề tài “{title}” cho lớp {classRecord.Name}. Học viên có thể lập nhóm và trình duyệt.";
    }

    private void ReviewProjectTeam(object? parameter, string action)
    {
        if (parameter is not TeacherProjectTeam team)
            throw new ArgumentException("Yêu cầu duyệt nhóm dự án không hợp lệ.", nameof(parameter));
        var topic = ProjectTopics.FirstOrDefault(candidate => candidate.Teams.Contains(team));
        if (topic is null)
            throw new ArgumentException("Nhóm không thuộc đề tài do giảng viên hiện tại quản lý.", nameof(parameter));

        if (team.Status != TeacherProjectTeamStatus.Pending)
        {
            StatusMessage = "Nhóm này đã được xử lý trước đó.";
            return;
        }
        if (action == "Approve")
        {
            var duplicateMembership = topic.Teams
                .Where(other => !ReferenceEquals(other, team) && other.Status == TeacherProjectTeamStatus.Approved)
                .SelectMany(other => other.Members)
                .Any(member => team.Members.Any(candidate => candidate.StudentCode == member.StudentCode));
            if (duplicateMembership)
            {
                StatusMessage = "Không thể duyệt: một thành viên đã thuộc nhóm khác được duyệt cho đề tài này.";
                return;
            }
            team.Status = TeacherProjectTeamStatus.Approved;
            team.ReviewNote = "Nhóm đã được giảng viên duyệt.";
            StatusMessage = $"Đã duyệt nhóm của {team.LeaderName}.";
        }
        else if (action == "Reject")
        {
            team.Status = TeacherProjectTeamStatus.Rejected;
            team.ReviewNote = "Vui lòng điều chỉnh thành viên hoặc kế hoạch nhóm rồi gửi lại.";
            StatusMessage = $"Đã yêu cầu nhóm của {team.LeaderName} chỉnh sửa.";
        }
        else
        {
            throw new ArgumentException("Thao tác duyệt nhóm không hợp lệ.", nameof(parameter));
        }
    }

    private void ToggleProjectTopic(object? parameter)
    {
        if (parameter is not TeacherProjectTopic topic || !ProjectTopics.Contains(topic))
            throw new ArgumentException("Đề tài cần cập nhật không hợp lệ.", nameof(parameter));

        topic.IsOpen = !topic.IsOpen;
        StatusMessage = topic.IsOpen
            ? $"Đã mở lại đề tài “{topic.Title}”."
            : $"Đã đóng nhận nhóm cho đề tài “{topic.Title}”.";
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
        if (NewQuestions.Count == 0)
        {
            StatusMessage = "Thêm tối thiểu một câu hỏi hoặc yêu cầu nộp tệp mã nguồn trước khi lưu vào ngân hàng.";
            return;
        }

        var assessment = new TeacherAssessment(
            $"ASSESS-{_nextAssessmentId++:000}",
            title,
            "Ngân hàng bài kiểm",
            duration,
            "Chưa giao",
            "Trong ngân hàng",
            NewQuestions.ToArray(),
            Array.Empty<TeacherAssessmentSubmission>(),
            isAssigned: false);
        BankAssessments.Insert(0, assessment);
        IsCreateDialogOpen = false;
        StatusMessage = $"Đã lưu bài “{title}” vào ngân hàng. Chọn bài để giao cho lớp khi sẵn sàng.";
    }

    private void AddQuestion()
    {
        if (!TryBuildQuestion(out var question))
            return;

        NewQuestions.Add(question!);
        ResetQuestionFields();
        StatusMessage = $"Đã thêm câu hỏi dạng {question!.TypeLabel.ToLowerInvariant()}.";
    }

    private bool TryBuildQuestion(out TeacherAssessmentQuestion? question)
    {
        question = null;
        var prompt = NewQuestionPrompt.Trim();
        if (prompt.Length == 0)
        {
            StatusMessage = "Nhập nội dung câu hỏi/yêu cầu trước khi thêm.";
            return false;
        }
        if (!decimal.TryParse(NewQuestionPoints, NumberStyles.Number, CultureInfo.InvariantCulture,
                out var points) || points <= 0)
        {
            StatusMessage = "Điểm câu hỏi phải là số lớn hơn 0.";
            return false;
        }

        var type = NewQuestionType switch
        {
            "Trắc nghiệm" => (TeacherAssessmentQuestionType?)TeacherAssessmentQuestionType.MultipleChoice,
            "Đúng / Sai" => TeacherAssessmentQuestionType.TrueFalse,
            "Tự luận" => TeacherAssessmentQuestionType.Essay,
            "Tệp mã nguồn" => TeacherAssessmentQuestionType.Code,
            _ => null
        };
        if (type is null)
        {
            StatusMessage = "Vui lòng chọn loại câu hỏi hợp lệ.";
            return false;
        }

        var options = type.Value switch
        {
            TeacherAssessmentQuestionType.TrueFalse => new[] { "Đúng", "Sai" },
            TeacherAssessmentQuestionType.MultipleChoice => NewQuestionOptions
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            _ => Array.Empty<string>()
        };
        if (type == TeacherAssessmentQuestionType.MultipleChoice && options.Length < 2)
        {
            StatusMessage = "Câu trắc nghiệm cần tối thiểu hai phương án, phân cách bằng dấu chấm phẩy.";
            return false;
        }

        question = new TeacherAssessmentQuestion(prompt, options, points, type.Value);
        return true;
    }

    private static int GetNextAssessmentId()
    {
        var ids = TeacherAssessmentStore.AssignedAssessments
            .Concat(TeacherAssessmentStore.BankAssessments)
            .Select(assessment => assessment.Id)
            .Where(id => id.StartsWith("ASSESS-", StringComparison.OrdinalIgnoreCase))
            .Select(id => int.TryParse(id["ASSESS-".Length..], out var value) ? value : 0);
        return Math.Max(2, ids.DefaultIfEmpty(0).Max()) + 1;
    }

    private void ResetQuestionFields()
    {
        NewQuestionPrompt = string.Empty;
        NewQuestionOptions = string.Empty;
        NewQuestionPoints = "10";
    }

    private void RemoveQuestion(object? parameter)
    {
        if (parameter is not TeacherAssessmentQuestion question)
            throw new ArgumentException("Câu hỏi cần xóa không hợp lệ.", nameof(parameter));
        NewQuestions.Remove(question);
    }

    private void AddQuestionToSelectedAssessment()
    {
        if (!CanEditQuestionContent || SelectedAssessment is null)
            return;
        if (!TryBuildQuestion(out var question))
            return;

        NewQuestions.Add(question!);
        OnPropertyChanged(nameof(CanAssignSelectedAssessment));
        CommandManager.InvalidateRequerySuggested();
        StatusMessage = "Đã thêm câu hỏi vào bài trong ngân hàng.";
    }

    private void RemoveAssessmentQuestion(object? parameter)
    {
        if (!CanEditQuestionContent ||
            parameter is not TeacherAssessmentQuestion question ||
            SelectedAssessment is null ||
            !NewQuestions.Contains(question))
            throw new ArgumentException("Câu hỏi ngân hàng không hợp lệ.", nameof(parameter));

        NewQuestions.Remove(question);
        OnPropertyChanged(nameof(CanAssignSelectedAssessment));
        CommandManager.InvalidateRequerySuggested();
    }

    private void OpenAssignAssessment(object? parameter)
    {
        var assessment = parameter as TeacherAssessment ?? SelectedAssessment;
        if (assessment is null || !BankAssessments.Contains(assessment))
        {
            StatusMessage = "Chỉ có thể giao bài đã lưu trong ngân hàng.";
            return;
        }
        if (ClassNames.Count == 0)
        {
            StatusMessage = "Bạn chưa được phân công lớp đang hoạt động nào để giao bài.";
            return;
        }

        SelectedAssessment = assessment;
        AssignmentClass = ClassNames[0];
        AssignmentDueDate = DateTime.Today.AddDays(7);
        IsAssignDialogOpen = true;
        StatusMessage = string.Empty;
    }

    private void AssignAssessment()
    {
        var assessment = SelectedAssessment;
        if (assessment is null || !BankAssessments.Contains(assessment))
        {
            StatusMessage = "Bài kiểm tra không còn trong ngân hàng.";
            return;
        }
        if (string.IsNullOrWhiteSpace(AssignmentClass) || !ClassNames.Contains(AssignmentClass))
        {
            StatusMessage = "Chọn một lớp đang được phân công cho bạn.";
            return;
        }
        if (AssignmentDueDate is null || AssignmentDueDate.Value.Date < DateTime.Today)
        {
            StatusMessage = "Hạn nộp phải là hôm nay hoặc một ngày trong tương lai.";
            return;
        }

        var classRecord = SchoolClassesViewModel.ScheduleRecords.FirstOrDefault(record =>
            record.IsActive &&
            record.Name.Equals(AssignmentClass, StringComparison.OrdinalIgnoreCase) &&
            record.Teachers.Any(teacher =>
                teacher.StartsWith(CurrentTeacherName, StringComparison.OrdinalIgnoreCase)));
        if (classRecord is null)
        {
            StatusMessage = "Không thể giao bài: lớp không còn nằm trong danh sách lớp được phân công.";
            return;
        }

        assessment.ClassName = classRecord.Name;
        assessment.DueDate = AssignmentDueDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        assessment.Status = "Đang mở";
        assessment.IsAssigned = true;
        OnPropertyChanged(nameof(IsSelectedAssessmentInBank));
        OnPropertyChanged(nameof(IsSelectedAssessmentAssigned));
        assessment.Submissions.Clear();
        var students = classRecord.Students.ToArray();
        foreach (var student in students)
        {
            assessment.Submissions.Add(new TeacherAssessmentSubmission(
                student.Name,
                string.Empty,
                null,
                "Chưa nộp",
                Array.Empty<TeacherSubmissionAnswer>(),
                student.StudentCode));
            UpdateStudentEvaluation(assessment, student.StudentCode, "—", "Chưa nộp");
        }

        BankAssessments.Remove(assessment);
        Assessments.Insert(0, assessment);
        IsAssignDialogOpen = false;
        OnPropertyChanged(nameof(HasNoAssessments));
        OnPropertyChanged(nameof(HasNoBankAssessments));
        OnPropertyChanged(nameof(CanAssignSelectedAssessment));
        StatusMessage = $"Đã giao bài “{assessment.Title}” cho lớp {classRecord.Name}.";
    }

    private void OnSelectedSubmissionsChanged(
        object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs args)
    {
        OnPropertyChanged(nameof(HasSubmissions));
        OnPropertyChanged(nameof(HasNoSubmissions));
        OnPropertyChanged(nameof(HasNoSelectedSubmission));
    }

    private void OpenAssessmentDetails(object? parameter)
    {
        if (parameter is not TeacherAssessment assessment ||
            (!Assessments.Contains(assessment) && !BankAssessments.Contains(assessment)))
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
        if (!SelectedAssessment.IsAssigned)
        {
            NewQuestions.Clear();
            foreach (var question in SelectedAssessment.Questions)
                NewQuestions.Add(question);
        }
        EditAssessmentTitle = SelectedAssessment.Title;
        EditAssessmentDuration = SelectedAssessment.DurationMinutes.ToString(CultureInfo.InvariantCulture);
        EditAssessmentDueDate = SelectedAssessment.IsAssigned
            ? SelectedAssessment.DueDate
            : string.Empty;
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
        if (SelectedAssessment.IsAssigned &&
            !DateTime.TryParseExact(EditAssessmentDueDate, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _))
        {
            StatusMessage = "Hạn hoàn thành cần đúng định dạng dd/MM/yyyy.";
            return;
        }

        var oldTitle = SelectedAssessment.Title;
        SelectedAssessment.Title = title;
        SelectedAssessment.DurationMinutes = duration;
        if (SelectedAssessment.IsAssigned)
        {
            SelectedAssessment.DueDate = EditAssessmentDueDate.Trim();
            RenameStudentEvaluations(SelectedAssessment, oldTitle, title);
        }
        else
        {
            SelectedAssessment.Questions.Clear();
            foreach (var question in NewQuestions)
                SelectedAssessment.Questions.Add(question);
            NewQuestions.Clear();
        }
        IsEditingAssessment = false;
        StatusMessage = $"Đã cập nhật bài “{title}” trong bản xem trước.";
    }

    private void CancelEditAssessment()
    {
        if (SelectedAssessment is not null)
        {
            EditAssessmentTitle = SelectedAssessment.Title;
            EditAssessmentDuration = SelectedAssessment.DurationMinutes.ToString(CultureInfo.InvariantCulture);
            EditAssessmentDueDate = SelectedAssessment.IsAssigned
                ? SelectedAssessment.DueDate
                : string.Empty;
        }
        NewQuestions.Clear();
        IsEditingAssessment = false;
        StatusMessage = "Đã hủy chỉnh sửa bài đánh giá.";
    }

    private void ToggleAssessmentStatus()
    {
        if (SelectedAssessment is null)
            return;

        if (!SelectedAssessment.IsAssigned)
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
        if (deleted.IsAssigned)
            RemoveStudentEvaluations(deleted);
        Assessments.Remove(deleted);
        BankAssessments.Remove(deleted);
        OnPropertyChanged(nameof(HasNoAssessments));
        OnPropertyChanged(nameof(HasNoBankAssessments));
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
        UpdateClassStudentEvaluation(SelectedAssessment, SelectedSubmission, score);
        StatusMessage = $"Đã lưu điểm {score:0.##} cho {SelectedSubmission.StudentName} trong bản xem trước.";
        OnPropertyChanged(nameof(CanGradeSelectedSubmission));
        CommandManager.InvalidateRequerySuggested();
    }

    private static void UpdateClassStudentEvaluation(
        TeacherAssessment? assessment,
        TeacherAssessmentSubmission submission,
        decimal score)
    {
        if (assessment is null || string.IsNullOrWhiteSpace(submission.StudentCode))
            return;

        UpdateStudentEvaluation(
            assessment,
            submission.StudentCode,
            score.ToString("0.##", CultureInfo.InvariantCulture),
            "Đã chấm");
    }

    private static void UpdateStudentEvaluation(
        TeacherAssessment assessment,
        string studentCode,
        string score,
        string status)
    {
        var student = SchoolStudentsViewModel.StudentRecords.FirstOrDefault(record =>
            record.StudentCode.Equals(studentCode, StringComparison.OrdinalIgnoreCase));
        if (student is null)
            return;

        var existingIndex = -1;
        var evaluationComment = $"Bài kiểm tra lớp {assessment.ClassName}.";
        for (var index = 0; index < student.Evaluations.Count; index++)
        {
            if (student.Evaluations[index].Title.Equals(assessment.Title, StringComparison.OrdinalIgnoreCase) &&
                student.Evaluations[index].Comment == evaluationComment)
            {
                existingIndex = index;
                break;
            }
        }

        var evaluation = new SchoolStudentEvaluation(
            assessment.Title,
            assessment.DueDate,
            score,
            status,
            evaluationComment);
        if (existingIndex >= 0)
            student.Evaluations[existingIndex] = evaluation;
        else
            student.Evaluations.Add(evaluation);
    }

    private static void RenameStudentEvaluations(TeacherAssessment assessment, string oldTitle, string newTitle)
    {
        var comment = $"Bài kiểm tra lớp {assessment.ClassName}.";
        foreach (var student in SchoolStudentsViewModel.StudentRecords.Where(student =>
                     student.RegisteredCourses.Contains(assessment.ClassName, StringComparer.OrdinalIgnoreCase)))
        {
            for (var index = 0; index < student.Evaluations.Count; index++)
            {
                var existing = student.Evaluations[index];
                if (existing.Title.Equals(oldTitle, StringComparison.OrdinalIgnoreCase) &&
                    existing.Comment == comment)
                {
                    student.Evaluations[index] = existing with { Title = newTitle };
                }
            }
        }
    }

    private static void RemoveStudentEvaluations(TeacherAssessment assessment)
    {
        var comment = $"Bài kiểm tra lớp {assessment.ClassName}.";
        foreach (var student in SchoolStudentsViewModel.StudentRecords.Where(student =>
                     student.RegisteredCourses.Contains(assessment.ClassName, StringComparer.OrdinalIgnoreCase)))
        {
            for (var index = student.Evaluations.Count - 1; index >= 0; index--)
            {
                if (student.Evaluations[index].Title.Equals(assessment.Title, StringComparison.OrdinalIgnoreCase) &&
                    student.Evaluations[index].Comment == comment)
                {
                    student.Evaluations.RemoveAt(index);
                }
            }
        }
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
