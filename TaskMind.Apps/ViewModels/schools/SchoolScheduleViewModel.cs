using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolScheduleViewModel : ViewModelBase
{
    private readonly Guid _schoolId;
    private readonly ISchoolCourseApiService _api;
    private readonly ObservableCollection<SchoolCourseOffering> _offerings = [];
    private readonly HashSet<SchoolCourseOffering> _observedOfferings = [];
    private SchoolManagementRecord? _selectedSubject;
    private SchoolSubjectTeacher? _selectedTeacher;
    private SchoolCourseOffering? _selectedOffering;
    private string _searchText = string.Empty;
    private string _selectedSubjectFilter = "Tất cả môn";
    private string _selectedTeacherFilter = "Tất cả giảng viên";
    private string _selectedDayFilter = "Tất cả thứ";
    private string _selectedRegistrationFilter = "Tất cả trạng thái";
    private bool _isCreatePopupOpen;
    private string _scheduleDays = string.Empty;
    private string _startTime = string.Empty;
    private string _endTime = string.Empty;
    private string _location = string.Empty;
    private string _capacity = "30";
    private string _statusMessage = string.Empty;
    private NotifyCollectionChangedEventHandler? _teacherCollectionChangedHandler;
    private bool _isLoaded;

    public SchoolScheduleViewModel(Guid schoolId, ISchoolCourseApiService? api = null)
    {
        if (schoolId == Guid.Empty)
            throw new ArgumentException("Mã cơ sở đào tạo không hợp lệ.", nameof(schoolId));
        _schoolId = schoolId;
        _api = api ?? SchoolCourseApiService.Shared;
        Subjects = [];
        AvailableTeachers = [];
        FilteredOfferings = [];
        SubjectFilters = [];
        TeacherFilters = [];
        DayFilters = [];
        RegistrationFilters = ["Tất cả trạng thái", "Đang mở đăng ký", "Chưa mở đăng ký"];
        AddOfferingCommand = new AsyncRelayCommand(AddOfferingAsync);
        OpenCreatePopupCommand = new RelayCommand(_ => OpenCreatePopup());
        CloseCreatePopupCommand = new RelayCommand(_ => CloseCreatePopup());
        ToggleRegistrationCommand = new AsyncRelayCommand(
            ToggleRegistrationAsync,
            () => SelectedOffering is not null);
        SelectedSubject = Subjects.FirstOrDefault();
        Offerings.CollectionChanged += OnOfferingsChanged;
        UpdateFilterOptions();
        ObserveOfferings();
        RefreshFilteredOfferings();
    }

    public ObservableCollection<SchoolManagementRecord> Subjects { get; }
    public ObservableCollection<SchoolSubjectTeacher> AvailableTeachers { get; }
    public ObservableCollection<SchoolCourseOffering> Offerings => _offerings;
    public ObservableCollection<SchoolCourseOffering> FilteredOfferings { get; }
    public ObservableCollection<string> SubjectFilters { get; }
    public ObservableCollection<string> TeacherFilters { get; }
    public ObservableCollection<string> DayFilters { get; }
    public ObservableCollection<string> RegistrationFilters { get; }
    public AsyncRelayCommand AddOfferingCommand { get; }
    public RelayCommand OpenCreatePopupCommand { get; }
    public RelayCommand CloseCreatePopupCommand { get; }
    public AsyncRelayCommand ToggleRegistrationCommand { get; }
    public string DataNotice => _isLoaded
        ? "DỮ LIỆU MÔN HỌC VÀ LỊCH TỪ TASKMIND API"
        : "ĐANG TẢI MÔN HỌC VÀ LỊCH TỪ TASKMIND API";
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasOfferings => Offerings.Count > 0;
    public bool HasFilteredOfferings => FilteredOfferings.Count > 0;
    public bool HasNoFilteredOfferings => !HasFilteredOfferings;
    public bool HasSelectedOffering => SelectedOffering is not null;
    public bool IsCreatePopupOpen
    {
        get => _isCreatePopupOpen;
        private set => SetProperty(ref _isCreatePopupOpen, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                RefreshFilteredOfferings();
        }
    }

    public string SelectedSubjectFilter
    {
        get => _selectedSubjectFilter;
        set
        {
            if (SetProperty(ref _selectedSubjectFilter, value))
                RefreshFilteredOfferings();
        }
    }

    public string SelectedTeacherFilter
    {
        get => _selectedTeacherFilter;
        set
        {
            if (SetProperty(ref _selectedTeacherFilter, value))
                RefreshFilteredOfferings();
        }
    }

    public string SelectedDayFilter
    {
        get => _selectedDayFilter;
        set
        {
            if (SetProperty(ref _selectedDayFilter, value))
                RefreshFilteredOfferings();
        }
    }

    public string SelectedRegistrationFilter
    {
        get => _selectedRegistrationFilter;
        set
        {
            if (SetProperty(ref _selectedRegistrationFilter, value))
                RefreshFilteredOfferings();
        }
    }

    public SchoolManagementRecord? SelectedSubject
    {
        get => _selectedSubject;
        set
        {
            var previousSubject = _selectedSubject;
            if (!SetProperty(ref _selectedSubject, value))
                return;

            if (_teacherCollectionChangedHandler is not null && previousSubject is not null)
                previousSubject.SubjectTeachers.CollectionChanged -= _teacherCollectionChangedHandler;

            if (_selectedSubject is not null)
            {
                _teacherCollectionChangedHandler = (_, _) => RefreshAvailableTeachers();
                _selectedSubject.SubjectTeachers.CollectionChanged += _teacherCollectionChangedHandler;
            }

            RefreshAvailableTeachers();
        }
    }

    public SchoolSubjectTeacher? SelectedTeacher
    {
        get => _selectedTeacher;
        set => SetProperty(ref _selectedTeacher, value);
    }

    public SchoolCourseOffering? SelectedOffering
    {
        get => _selectedOffering;
        set
        {
            if (SetProperty(ref _selectedOffering, value))
            {
                OnPropertyChanged(nameof(HasSelectedOffering));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string ScheduleDays
    {
        get => _scheduleDays;
        set => SetProperty(ref _scheduleDays, value);
    }

    public string StartTime
    {
        get => _startTime;
        set => SetProperty(ref _startTime, value);
    }

    public string EndTime
    {
        get => _endTime;
        set => SetProperty(ref _endTime, value);
    }

    public string Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }

    public string Capacity
    {
        get => _capacity;
        set => SetProperty(ref _capacity, value);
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

    public async Task InitializeAsync()
    {
        if (_isLoaded)
            return;

        try
        {
            var coursesTask = _api.ListCoursesAsync(_schoolId);
            var teachersTask = _api.ListTeachersAsync(_schoolId);
            var offeringsTask = _api.ListOfferingsAsync(_schoolId);
            await Task.WhenAll(coursesTask, teachersTask, offeringsTask);

            var teachers = teachersTask.Result.ToDictionary(item => item.AccountId);
            Subjects.Clear();
            foreach (var course in coursesTask.Result)
            {
                var assignedTeacher = teachers.TryGetValue(course.TeacherId, out var teacher)
                    ? new SchoolSubjectTeacher(
                        teacher.AccountId,
                        string.IsNullOrWhiteSpace(teacher.NickName)
                            ? $"{teacher.FirstName} {teacher.LastName}".Trim()
                            : teacher.NickName,
                        "Giảng viên")
                    : null;
                Subjects.Add(new SchoolManagementRecord(
                    course.Id,
                    course.Name,
                    $"{course.StudentIds.Count} học viên",
                    subjectTeachers: assignedTeacher is null ? [] : [assignedTeacher]));
            }

            _offerings.Clear();
            foreach (var offering in offeringsTask.Result)
            {
                var teacherName = teachers.TryGetValue(offering.TeacherId, out var assignedTeacher)
                    ? string.IsNullOrWhiteSpace(assignedTeacher.NickName)
                        ? $"{assignedTeacher.FirstName} {assignedTeacher.LastName}".Trim()
                        : assignedTeacher.NickName
                    : "Giảng viên không còn hoạt động";
                _offerings.Add(new SchoolCourseOffering(
                    offering.Id,
                    offering.CourseName,
                    teacherName,
                    FormatScheduleDays(offering.ScheduleDays),
                    offering.StartTime,
                    offering.EndTime,
                    offering.Location,
                    offering.Capacity,
                    offering.IsRegistrationOpen,
                    offering.CourseId,
                    offering.TeacherId));
            }

            SelectedSubject = Subjects.FirstOrDefault();
            _isLoaded = true;
            UpdateFilterOptions();
            RefreshFilteredOfferings();
            SelectedOffering = FilteredOfferings.FirstOrDefault();
            StatusMessage = $"Đã tải {Subjects.Count} môn học và {Offerings.Count} lịch.";
        }
        catch (TaskMindApiException exception)
        {
            _isLoaded = true;
            StatusMessage = $"Không thể tải dữ liệu lịch học: {exception.Message}";
        }
        OnPropertyChanged(nameof(DataNotice));
    }

    private void RefreshAvailableTeachers()
    {
        AvailableTeachers.Clear();
        if (SelectedSubject is not null)
        {
            foreach (var teacher in SelectedSubject.SubjectTeachers)
                AvailableTeachers.Add(teacher);
        }

        SelectedTeacher = AvailableTeachers.FirstOrDefault();
    }

    private void OnOfferingsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        ObserveOfferings();
        UpdateFilterOptions();
        RefreshFilteredOfferings();
        OnPropertyChanged(nameof(HasOfferings));
    }

    private void ObserveOfferings()
    {
        foreach (var offering in _observedOfferings.Where(item => !Offerings.Contains(item)).ToArray())
        {
            offering.PropertyChanged -= OnOfferingChanged;
            _observedOfferings.Remove(offering);
        }

        foreach (var offering in Offerings)
        {
            if (_observedOfferings.Add(offering))
                offering.PropertyChanged += OnOfferingChanged;
        }
    }

    private void OnOfferingChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(SchoolCourseOffering.IsRegistrationOpen))
            RefreshFilteredOfferings();
    }

    private void UpdateFilterOptions()
    {
        var selectedSubject = SelectedSubjectFilter;
        var selectedTeacher = SelectedTeacherFilter;
        var selectedDay = SelectedDayFilter;
        ReplaceFilterOptions(SubjectFilters, "Tất cả môn",
            Offerings.Select(item => item.SubjectName));
        ReplaceFilterOptions(TeacherFilters, "Tất cả giảng viên",
            Offerings.Select(item => item.TeacherName));
        ReplaceFilterOptions(DayFilters, "Tất cả thứ",
            Offerings.SelectMany(item => GetDays(item.ScheduleDays)));

        SelectedSubjectFilter = SubjectFilters.Contains(selectedSubject)
            ? selectedSubject
            : "Tất cả môn";
        SelectedTeacherFilter = TeacherFilters.Contains(selectedTeacher)
            ? selectedTeacher
            : "Tất cả giảng viên";
        SelectedDayFilter = DayFilters.Contains(selectedDay)
            ? selectedDay
            : "Tất cả thứ";
    }

    private void RefreshFilteredOfferings()
    {
        var search = SearchText.Trim();
        var filtered = Offerings
            .Where(offering =>
                SelectedSubjectFilter == "Tất cả môn" ||
                offering.SubjectName.Equals(SelectedSubjectFilter, StringComparison.OrdinalIgnoreCase))
            .Where(offering =>
                SelectedTeacherFilter == "Tất cả giảng viên" ||
                offering.TeacherName.Equals(SelectedTeacherFilter, StringComparison.OrdinalIgnoreCase))
            .Where(offering =>
                SelectedDayFilter == "Tất cả thứ" ||
                GetDays(offering.ScheduleDays).Contains(SelectedDayFilter, StringComparer.OrdinalIgnoreCase))
            .Where(offering => SelectedRegistrationFilter switch
            {
                "Đang mở đăng ký" => offering.IsRegistrationOpen,
                "Chưa mở đăng ký" => !offering.IsRegistrationOpen,
                _ => true
            })
            .Where(offering => search.Length == 0 ||
                offering.SubjectName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                offering.TeacherName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                offering.ScheduleSummary.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                offering.Location.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        FilteredOfferings.Clear();
        foreach (var offering in filtered)
            FilteredOfferings.Add(offering);

        if (SelectedOffering is not null && !FilteredOfferings.Contains(SelectedOffering))
            SelectedOffering = null;
        else if (SelectedOffering is null && FilteredOfferings.Count > 0)
            SelectedOffering = FilteredOfferings[0];

        OnPropertyChanged(nameof(HasFilteredOfferings));
        OnPropertyChanged(nameof(HasNoFilteredOfferings));
    }

    private static void ReplaceFilterOptions(
        ObservableCollection<string> options,
        string allLabel,
        IEnumerable<string> values)
    {
        options.Clear();
        options.Add(allLabel);
        foreach (var value in values
                     .Where(value => !string.IsNullOrWhiteSpace(value))
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(value => value, StringComparer.CurrentCultureIgnoreCase))
        {
            options.Add(value);
        }
    }

    private static IEnumerable<string> GetDays(string scheduleDays) =>
        scheduleDays.Split([',', ';', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private async Task AddOfferingAsync()
    {
        if (!TryBuildOffering(
                SelectedSubject,
                SelectedTeacher?.Name,
                ScheduleDays,
                StartTime,
                EndTime,
                Location,
                Capacity,
                false,
                out var offering,
                out var error))
        {
            StatusMessage = error;
            return;
        }

        if (IsDuplicate(offering!, Offerings))
        {
            StatusMessage = "Lịch học này đã tồn tại trong danh sách.";
            return;
        }

        if (FindScheduleConflict(offering!, Offerings) is { } conflict)
        {
            StatusMessage = conflict;
            return;
        }

        if (SelectedSubject is null ||
            SelectedTeacher is null ||
            !TryConvertScheduleDays(ScheduleDays, out var apiDays))
        {
            StatusMessage = "Thứ học phải chọn từ Thứ 2 đến Chủ nhật.";
            return;
        }

        try
        {
            var id = await _api.CreateOfferingAsync(
                _schoolId,
                SelectedSubject.Id,
                SelectedTeacher.Id,
                apiDays,
                offering!.StartTime,
                offering.EndTime,
                offering.Location,
                offering.Capacity);
            var savedOffering = new SchoolCourseOffering(
                id,
                offering.SubjectName,
                offering.TeacherName,
                offering.ScheduleDays,
                offering.StartTime,
                offering.EndTime,
                offering.Location,
                offering.Capacity,
                false,
                SelectedSubject.Id,
                SelectedTeacher.Id);
            Offerings.Add(savedOffering);
            SelectedOffering = savedOffering;
            OnPropertyChanged(nameof(HasOfferings));
            StatusMessage = $"Đã tạo lịch môn “{savedOffering.SubjectName}” qua API.";
            IsCreatePopupOpen = false;
            ClearOfferingForm();
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tạo lịch học: {exception.Message}";
        }
    }

    private void OpenCreatePopup()
    {
        StatusMessage = string.Empty;
        IsCreatePopupOpen = true;
    }

    private void CloseCreatePopup()
    {
        IsCreatePopupOpen = false;
        ClearOfferingForm();
        StatusMessage = string.Empty;
    }

    private void ClearOfferingForm()
    {
        ScheduleDays = string.Empty;
        StartTime = string.Empty;
        EndTime = string.Empty;
        Location = string.Empty;
        Capacity = "30";
    }

    private async Task ToggleRegistrationAsync()
    {
        var offering = SelectedOffering;
        if (offering is null)
            return;

        var isOpen = !offering.IsRegistrationOpen;
        try
        {
            await _api.SetRegistrationAsync(_schoolId, offering.Id, isOpen);
            offering.IsRegistrationOpen = isOpen;
            StatusMessage = isOpen
                ? $"Đã mở đăng ký môn “{offering.SubjectName}”."
                : $"Đã đóng đăng ký môn “{offering.SubjectName}”.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể thay đổi trạng thái đăng ký: {exception.Message}";
        }
    }

    private static bool TryBuildOffering(
        SchoolManagementRecord? subject,
        string? teacherName,
        string scheduleDays,
        string startTime,
        string endTime,
        string location,
        string capacityText,
        bool isRegistrationOpen,
        out SchoolCourseOffering? offering,
        out string error)
    {
        offering = null;
        if (subject is null)
        {
            error = "Vui lòng chọn môn học.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(teacherName) ||
            !subject.SubjectTeachers.Any(teacher =>
                string.Equals(teacher.Name, teacherName, StringComparison.OrdinalIgnoreCase)))
        {
            error = "Vui lòng chọn giảng viên thuộc bộ môn đã chọn.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(scheduleDays) ||
            !TryParseTime(startTime, out var start) ||
            !TryParseTime(endTime, out var end) ||
            start >= end)
        {
            error = "Vui lòng nhập thứ học và khoảng giờ hợp lệ (HH:mm), giờ kết thúc phải sau giờ bắt đầu.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            error = "Vui lòng nhập phòng học hoặc địa điểm.";
            return false;
        }

        if (!int.TryParse(capacityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var capacity) ||
            capacity <= 0)
        {
            error = "Sĩ số tối đa phải là số nguyên dương.";
            return false;
        }

        offering = new SchoolCourseOffering(
            Guid.NewGuid(),
            subject.Name,
            teacherName.Trim(),
            scheduleDays.Trim(),
            start.ToString("HH:mm", CultureInfo.InvariantCulture),
            end.ToString("HH:mm", CultureInfo.InvariantCulture),
            location.Trim(),
            capacity,
            isRegistrationOpen);
        error = string.Empty;
        return true;
    }

    private static bool TryParseTime(string value, out TimeOnly time) =>
        TimeOnly.TryParseExact(
            value.Trim(),
            ["H:mm", "HH:mm"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time);

    private static bool IsDuplicate(
        SchoolCourseOffering candidate,
        IEnumerable<SchoolCourseOffering> offerings) =>
        offerings.Any(existing =>
            string.Equals(existing.SubjectName, candidate.SubjectName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(existing.TeacherName, candidate.TeacherName, StringComparison.OrdinalIgnoreCase) &&
            SameDays(existing.ScheduleDays, candidate.ScheduleDays) &&
            existing.StartTime == candidate.StartTime &&
            existing.EndTime == candidate.EndTime);

    private static string? FindScheduleConflict(
        SchoolCourseOffering candidate,
        IEnumerable<SchoolCourseOffering> offerings)
    {
        if (!TryParseTime(candidate.StartTime, out var candidateStart) ||
            !TryParseTime(candidate.EndTime, out var candidateEnd))
            throw new InvalidOperationException("Lịch đã lưu có khung giờ không hợp lệ.");

        foreach (var existing in offerings)
        {
            if (!TryParseTime(existing.StartTime, out var existingStart) ||
                !TryParseTime(existing.EndTime, out var existingEnd))
                throw new InvalidOperationException($"Lịch “{existing.SubjectName}” có khung giờ không hợp lệ.");

            if (!SameDays(existing.ScheduleDays, candidate.ScheduleDays) ||
                candidateStart >= existingEnd ||
                existingStart >= candidateEnd)
                continue;

            if (string.Equals(existing.TeacherName, candidate.TeacherName, StringComparison.OrdinalIgnoreCase))
                return $"Giảng viên {candidate.TeacherName} bị trùng giờ với môn “{existing.SubjectName}”.";

            if (string.Equals(existing.Location, candidate.Location, StringComparison.OrdinalIgnoreCase))
                return $"Phòng {candidate.Location} bị trùng giờ với môn “{existing.SubjectName}”.";
        }

        return null;
    }

    private static bool SameDays(string first, string second)
    {
        var firstDays = first.Split([',', ';', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var secondDays = second.Split([',', ';', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return firstDays.Intersect(secondDays, StringComparer.OrdinalIgnoreCase).Any();
    }

    private static bool TryConvertScheduleDays(string text, out string value)
    {
        var days = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Thứ 2"] = "Monday",
            ["Thứ 3"] = "Tuesday",
            ["Thứ 4"] = "Wednesday",
            ["Thứ 5"] = "Thursday",
            ["Thứ 6"] = "Friday",
            ["Thứ 7"] = "Saturday",
            ["Chủ nhật"] = "Sunday"
        };
        var parts = text.Split([',', ';', '|'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(part => !days.ContainsKey(part)))
        {
            value = string.Empty;
            return false;
        }

        value = string.Join(", ", parts.Select(part => days[part]).Distinct(StringComparer.Ordinal));
        return true;
    }

    private static string FormatScheduleDays(string value)
    {
        var dayNames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Monday"] = "Thứ 2",
            ["Tuesday"] = "Thứ 3",
            ["Wednesday"] = "Thứ 4",
            ["Thursday"] = "Thứ 5",
            ["Friday"] = "Thứ 6",
            ["Saturday"] = "Thứ 7",
            ["Sunday"] = "Chủ nhật"
        };
        var parts = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(part => !dayNames.ContainsKey(part)))
            throw new TaskMindApiException($"API trả về ngày học không hợp lệ: {value}.");
        return string.Join(", ", parts.Select(part => dayNames[part]));
    }
}
