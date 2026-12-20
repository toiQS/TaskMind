using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolScheduleViewModel : ViewModelBase
{
    private static readonly ObservableCollection<SchoolCourseOffering> _offerings = CreateOfferings();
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
    private readonly Dictionary<string, Guid> _courseIds = new(StringComparer.OrdinalIgnoreCase);

    public SchoolScheduleViewModel()
    {
        Subjects = SchoolSubjectsViewModel.SubjectRecords;
        AvailableTeachers = [];
        FilteredOfferings = [];
        SubjectFilters = [];
        TeacherFilters = [];
        DayFilters = [];
        RegistrationFilters = ["Tất cả trạng thái", "Đang mở đăng ký", "Chưa mở đăng ký"];
        AddOfferingCommand = new RelayCommand(_ => AddOffering());
        OpenCreatePopupCommand = new RelayCommand(_ => OpenCreatePopup());
        CloseCreatePopupCommand = new RelayCommand(_ => CloseCreatePopup());
        ImportExcelCommand = new RelayCommand(_ => ImportExcel());
        ToggleRegistrationCommand = new RelayCommand(
            _ => ToggleRegistration(),
            _ => SelectedOffering is not null);
        SelectedSubject = Subjects.FirstOrDefault();
        Offerings.CollectionChanged += OnOfferingsChanged;
        UpdateFilterOptions();
        ObserveOfferings();
        RefreshFilteredOfferings();
        SelectedOffering = FilteredOfferings.FirstOrDefault();
        _ = LoadAsync();
    }

    public ObservableCollection<SchoolManagementRecord> Subjects { get; }
    public ObservableCollection<SchoolSubjectTeacher> AvailableTeachers { get; }
    public ObservableCollection<SchoolCourseOffering> Offerings => _offerings;
    public ObservableCollection<SchoolCourseOffering> FilteredOfferings { get; }
    public ObservableCollection<string> SubjectFilters { get; }
    public ObservableCollection<string> TeacherFilters { get; }
    public ObservableCollection<string> DayFilters { get; }
    public ObservableCollection<string> RegistrationFilters { get; }
    public RelayCommand AddOfferingCommand { get; }
    public RelayCommand OpenCreatePopupCommand { get; }
    public RelayCommand CloseCreatePopupCommand { get; }
    public RelayCommand ImportExcelCommand { get; }
    public RelayCommand ToggleRegistrationCommand { get; }
    public string DataNotice { get; private set; } =
        "Đợt mở môn/API course-offerings cần schoolId; API /me/schedule đang được kiểm tra.";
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
    public string ImportColumns =>
        "Excel (.xlsx): Tên môn học, Giảng viên, Thứ học, Giờ bắt đầu, Giờ kết thúc, Phòng học; " +
        "Sĩ số tối đa và Mở đăng ký là tùy chọn. Thời gian dùng HH:mm, theo giờ Việt Nam (GMT+7).";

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

    public sealed record SchedulePage(IReadOnlyList<ScheduleEntryResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ScheduleEntryResponse(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
        string Location, string Category, string Status);
    public sealed record CoursePage(IReadOnlyList<CourseResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record CourseResponse(Guid Id, string Name, string Code, string TeacherName, string Status);
    public sealed record OfferingPage(IReadOnlyList<OfferingResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record OfferingResponse(Guid Id, Guid CourseId, string CourseName, string Term,
        DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, bool IsRegistrationOpen);

    private async Task LoadAsync()
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            DataNotice = "Không thể tải lịch môn: thiếu organizationId của trường.";
            return;
        }

        var courses = await ApiServices.Shared.GetAsync<CoursePage>(
            $"schools/{schoolId}/courses?page=1&pageSize=100");
        if (courses.Succeeded && courses.Data is not null)
        {
            _courseIds.Clear();
            foreach (var course in courses.Data.Items)
                _courseIds[course.Name] = course.Id;
        }

        var offerings = await ApiServices.Shared.GetAsync<OfferingPage>(
            $"schools/{schoolId}/course-offerings");
        if (!offerings.Succeeded || offerings.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI ĐỢT MỞ MÔN TỪ API: " + offerings.Message;
            return;
        }

        Offerings.Clear();
        foreach (var item in offerings.Data.Items)
        {
            Offerings.Add(new SchoolCourseOffering(
                item.Id,
                item.CourseName,
                string.Empty,
                item.Term,
                item.StartsAt.ToLocalTime().ToString("HH:mm"),
                item.EndsAt.ToLocalTime().ToString("HH:mm"),
                string.Empty,
                item.Capacity,
                item.IsRegistrationOpen));
        }
        DataNotice = "ĐỢT MỞ MÔN TỪ API";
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

    private void AddOffering()
    {
        _ = AddOfferingAsync();
    }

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

        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            StatusMessage = "Không thể tạo đợt mở môn: thiếu organizationId của trường.";
            return;
        }
        var courseId = SelectedSubject is not null && _courseIds.TryGetValue(SelectedSubject.Name, out var id)
            ? id
            : Guid.Empty;
        if (courseId == Guid.Empty)
        {
            StatusMessage = "Không thể tạo đợt mở môn: môn học chưa khớp khóa học từ API.";
            return;
        }
        var start = TimeSpan.TryParse(StartTime, out var startSpan) ? startSpan : TimeSpan.Zero;
        var end = TimeSpan.TryParse(EndTime, out var endSpan) ? endSpan : startSpan.Add(TimeSpan.FromHours(1));
        var today = DateTime.Today;
        var response = await ApiServices.Shared.PostAsync<OfferingResponse>(
            $"schools/{schoolId}/course-offerings",
            new
            {
                courseId,
                term = ScheduleDays.Trim(),
                startsAt = new DateTimeOffset(today.Add(start), TimeSpan.FromHours(7)),
                endsAt = new DateTimeOffset(today.Add(end), TimeSpan.FromHours(7)),
                capacity = int.TryParse(Capacity, out var capacity) ? capacity : 30
            });
        if (!response.Succeeded || response.Data is null)
        {
            StatusMessage = "Không thể tạo đợt mở môn: " + response.Message;
            return;
        }
        Offerings.Add(new SchoolCourseOffering(
            response.Data.Id,
            response.Data.CourseName,
            SelectedTeacher?.Name ?? string.Empty,
            response.Data.Term,
            response.Data.StartsAt.ToLocalTime().ToString("HH:mm"),
            response.Data.EndsAt.ToLocalTime().ToString("HH:mm"),
            Location,
            response.Data.Capacity,
            response.Data.IsRegistrationOpen));
        SelectedOffering = offering;
        OnPropertyChanged(nameof(HasOfferings));
        StatusMessage = $"Đã thêm đợt mở môn “{offering!.SubjectName}” qua API.";
        IsCreatePopupOpen = false;
        ClearOfferingForm();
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

    private void ToggleRegistration()
    {
        _ = ToggleRegistrationAsync();
    }

    private async Task ToggleRegistrationAsync()
    {
        var offering = SelectedOffering;
        if (offering is null)
            return;
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            StatusMessage = "Không thể đổi trạng thái đăng ký: thiếu organizationId của trường.";
            return;
        }
        var isOpen = !offering.IsRegistrationOpen;
        var response = await ApiServices.Shared.PatchAsync<object>(
            $"schools/{schoolId}/course-offerings/{offering.Id}/registration",
            new { isOpen });
        if (!response.Succeeded)
        {
            StatusMessage = "Không thể đổi trạng thái đăng ký: " + response.Message;
            return;
        }
        offering.IsRegistrationOpen = isOpen;
        StatusMessage = isOpen
            ? $"Đã mở đăng ký môn “{offering.SubjectName}” qua API."
            : $"Đã đóng đăng ký môn “{offering.SubjectName}” qua API.";
    }

    private void ImportExcel()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Chọn tệp Excel lịch môn học",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var importedRows = SchoolExcelImportService.ReadSchedules(dialog.FileName);
            var stagedOfferings = new List<SchoolCourseOffering>();
            var duplicateCount = 0;

            foreach (var row in importedRows)
            {
                var subject = Subjects.FirstOrDefault(record =>
                    string.Equals(record.Name, row.SubjectName, StringComparison.OrdinalIgnoreCase));
                if (subject is null)
                    throw new InvalidDataException($"Không tìm thấy bộ môn “{row.SubjectName}” trong danh mục.");

                var teacher = subject.SubjectTeachers.FirstOrDefault(item =>
                    string.Equals(item.Name, row.TeacherName, StringComparison.OrdinalIgnoreCase));
                if (teacher is null)
                {
                    throw new InvalidDataException(
                        $"Giảng viên “{row.TeacherName}” không thuộc bộ môn “{subject.Name}”.");
                }

                if (!TryBuildOffering(
                        subject,
                        teacher.Name,
                        row.ScheduleDays,
                        row.StartTime,
                        row.EndTime,
                        row.Location,
                        row.Capacity.ToString(CultureInfo.InvariantCulture),
                        row.IsRegistrationOpen,
                        out var offering,
                        out var error))
                {
                    throw new InvalidDataException($"Lịch “{subject.Name}”: {error}");
                }

                if (IsDuplicate(offering!, stagedOfferings) || IsDuplicate(offering!, Offerings))
                {
                    duplicateCount++;
                    continue;
                }

                if (FindScheduleConflict(offering!, Offerings.Concat(stagedOfferings)) is { } conflict)
                    throw new InvalidDataException(conflict);

                stagedOfferings.Add(offering!);
            }

            foreach (var offering in stagedOfferings)
                Offerings.Add(offering);

            if (stagedOfferings.Count > 0)
            {
                SelectedOffering = stagedOfferings[0];
                OnPropertyChanged(nameof(HasOfferings));
            }

            StatusMessage = stagedOfferings.Count == 0 && duplicateCount == 0
                ? "Tệp Excel không có lịch hợp lệ để nhập."
                : duplicateCount == 0
                    ? $"Đã nhập {stagedOfferings.Count} lịch môn học vào bản xem trước."
                    : $"Đã nhập {stagedOfferings.Count} lịch; bỏ qua {duplicateCount} lịch bị trùng.";
        }
        catch (InvalidDataException exception)
        {
            StatusMessage = $"Không thể nhập lịch: {exception.Message}";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidOperationException
                or OverflowException or System.Xml.XmlException)
        {
            StatusMessage = $"Không thể nhập lịch: {exception.Message}";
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

    private static ObservableCollection<SchoolCourseOffering> CreateOfferings()
    {
        var subjects = SchoolSubjectsViewModel.SubjectRecords;
        return
        [
            CreateSampleOffering(subjects[0], 0, "Thứ 2, Thứ 4", "08:00", "09:30", "Phòng A101", 30, true),
            CreateSampleOffering(subjects[1], 0, "Thứ 3", "13:30", "15:00", "Phòng B203", 24, false),
            CreateSampleOffering(subjects[2], 0, "Thứ 6", "09:00", "10:30", "Phòng C102", 28, false)
        ];
    }

    private static SchoolCourseOffering CreateSampleOffering(
        SchoolManagementRecord subject,
        int teacherIndex,
        string days,
        string start,
        string end,
        string location,
        int capacity,
        bool isRegistrationOpen)
    {
        var teacher = subject.SubjectTeachers[teacherIndex];
        return new SchoolCourseOffering(
            Guid.NewGuid(),
            subject.Name,
            teacher.Name,
            days,
            start,
            end,
            location,
            capacity,
            isRegistrationOpen);
    }
}
