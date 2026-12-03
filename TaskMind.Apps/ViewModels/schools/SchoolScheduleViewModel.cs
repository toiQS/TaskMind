using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolScheduleViewModel : ViewModelBase
{
    private static readonly ObservableCollection<SchoolCourseOffering> _offerings = CreateOfferings();
    private SchoolManagementRecord? _selectedSubject;
    private SchoolSubjectTeacher? _selectedTeacher;
    private SchoolCourseOffering? _selectedOffering;
    private string _scheduleDays = string.Empty;
    private string _startTime = string.Empty;
    private string _endTime = string.Empty;
    private string _location = string.Empty;
    private string _capacity = "30";
    private string _statusMessage = string.Empty;
    private NotifyCollectionChangedEventHandler? _teacherCollectionChangedHandler;

    public SchoolScheduleViewModel()
    {
        Subjects = SchoolSubjectsViewModel.SubjectRecords;
        AvailableTeachers = [];
        AddOfferingCommand = new RelayCommand(_ => AddOffering());
        ImportExcelCommand = new RelayCommand(_ => ImportExcel());
        ToggleRegistrationCommand = new RelayCommand(
            _ => ToggleRegistration(),
            _ => SelectedOffering is not null);
        SelectedSubject = Subjects.FirstOrDefault();
        SelectedOffering = Offerings.FirstOrDefault();
    }

    public ObservableCollection<SchoolManagementRecord> Subjects { get; }
    public ObservableCollection<SchoolSubjectTeacher> AvailableTeachers { get; }
    public ObservableCollection<SchoolCourseOffering> Offerings => _offerings;
    public RelayCommand AddOfferingCommand { get; }
    public RelayCommand ImportExcelCommand { get; }
    public RelayCommand ToggleRegistrationCommand { get; }
    public string DataNotice => "Dữ liệu minh họa, chỉ lưu trong bản xem trước và chưa kết nối API.";
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasOfferings => Offerings.Count > 0;
    public bool HasSelectedOffering => SelectedOffering is not null;
    public string ImportColumns =>
        "Excel (.xlsx): Tên môn học, Giảng viên, Thứ học, Giờ bắt đầu, Giờ kết thúc, Phòng học; " +
        "Sĩ số tối đa và Mở đăng ký là tùy chọn. Thời gian dùng HH:mm, theo giờ Việt Nam (GMT+7).";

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

    private void AddOffering()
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

        Offerings.Add(offering!);
        SelectedOffering = offering;
        OnPropertyChanged(nameof(HasOfferings));
        StatusMessage = $"Đã thêm lịch môn “{offering!.SubjectName}” vào bản xem trước.";
    }

    private void ToggleRegistration()
    {
        if (SelectedOffering is null)
            return;

        SelectedOffering.IsRegistrationOpen = !SelectedOffering.IsRegistrationOpen;
        StatusMessage = SelectedOffering.IsRegistrationOpen
            ? $"Đã mở đăng ký môn “{SelectedOffering.SubjectName}” cho học viên trong bản xem trước."
            : $"Đã đóng đăng ký môn “{SelectedOffering.SubjectName}” trong bản xem trước.";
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
            $"OFFERING-{Guid.NewGuid():N}",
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
            $"SAMPLE-{subject.Id}",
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
