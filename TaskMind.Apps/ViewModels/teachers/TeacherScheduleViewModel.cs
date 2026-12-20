using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Teachers;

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
        _ = LoadAsync();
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
    public string DataNotice { get; private set; } = "Đang tải lịch cá nhân từ API...";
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

    public sealed record SchedulePage(IReadOnlyList<ScheduleResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ScheduleResponse(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
        string Location, string Category, string Status = "Scheduled");

    private async Task LoadAsync()
    {
        var response = await ApiServices.Shared.GetAsync<SchedulePage>(
            $"me/schedule?from={_weekStart:yyyy-MM-dd}&to={_weekStart.AddDays(6):yyyy-MM-dd}");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API; " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        foreach (var entry in response.Data.Items)
        {
            if (Events.Any(item => item.Id == entry.Id))
                continue;
            Events.Add(new TeacherScheduleEntry(
                entry.Id,
                entry.Title,
                entry.Category,
                entry.StartsAt.LocalDateTime,
                entry.StartsAt.ToString("HH:mm"),
                entry.Location,
                entry.Category));
        }
        DataNotice = "DỮ LIỆU LỊCH TỪ API";
        OnPropertyChanged(nameof(DataNotice));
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
        foreach (var entry in Events.Where(entry => entry.IsSchoolClass).ToArray())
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
                    Guid.NewGuid(),
                    record.Name,
                    "Giảng dạy",
                    day,
                    record.ScheduleTime,
                    string.IsNullOrWhiteSpace(record.ScheduleLocation) ? "Chưa xếp phòng" : record.ScheduleLocation,
                    record.Name,
                    IsSchoolClass: true));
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

    private void CreateEvent() => _ = CreateEventAsync();

    private async Task CreateEventAsync()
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
        var time = TimeOnly.Parse(NewEventTime.Trim());
        var startsAt = new DateTimeOffset(date.Add(time.ToTimeSpan()), TimeSpan.FromHours(7));
        var response = await ApiServices.Shared.PostAsync<ScheduleResponse>("me/schedule", new
        {
            title,
            startsAt,
            endsAt = startsAt.AddMinutes(60),
            location = string.IsNullOrWhiteSpace(NewEventLocation) ? "Chưa xếp phòng" : NewEventLocation.Trim(),
            category = NewEventType,
            relatedEntityId = (Guid?)null
        });
        if (!response.Succeeded || response.Data is null)
        {
            StatusMessage = "Không thể lưu lịch lên API: " + response.Message;
            return;
        }
        Events.Add(new(
            response.Data.Id,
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
        StatusMessage = $"Đã thêm lịch “{title}” qua API.";
    }

    private void RemoveEvent(object? parameter)
    {
        if (parameter is not TeacherScheduleEntry scheduleEvent)
            throw new ArgumentException("Lịch trình cần xóa không hợp lệ.", nameof(parameter));
        StatusMessage = "API hiện không hỗ trợ xóa sự kiện lịch (/me/schedule không có DELETE); mục chưa bị thay đổi.";
        OnPropertyChanged(nameof(SelectedDayEvents));
    }

    private static DateTime GetMonday(DateTime date) =>
        date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}

