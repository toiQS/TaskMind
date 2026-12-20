using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolStudentsViewModel : ViewModelBase
{
    private static ObservableCollection<SchoolStudentRecord>? _studentRecords;
    private static readonly HashSet<SchoolStudentRecord> ObservedStudents = [];
    private static readonly HashSet<SchoolManagementRecord> ObservedClasses = [];
    private static ObservableCollection<SchoolManagementRecord>? _classRecords;
    private readonly HashSet<SchoolStudentRecord> _observedVisibleStudents = [];

    private SchoolStudentRecord? _selectedStudent;
    private string _searchText = string.Empty;
    private string _selectedYearFilter = "Tất cả năm";
    private string _selectedCohortFilter = "Tất cả khóa";
    private string _selectedFacultyFilter = "Tất cả khoa";
    private string _selectedClassFilter = "Tất cả lớp";
    private bool _showArchived;
    private string _newStudentCode = string.Empty;
    private string _newStudentName = string.Empty;
    private string _newAssignedTeacher = string.Empty;
    private string _newAcademicYear = "2026-2027";
    private string _newCohort = "K2026";
    private string _newRegisteredCourses = string.Empty;
    private string _editName = string.Empty;
    private string _editAssignedTeacher = string.Empty;
    private string _editAcademicYear = string.Empty;
    private string _editCohort = string.Empty;
    private string _editAdmissionStatus = string.Empty;
    private string _editRegisteredCourses = string.Empty;
    private string _statusMessage = string.Empty;

    public SchoolStudentsViewModel()
    {
        Students = GetStudentRecords();
        VisibleStudents = [];
        TeacherNames = GetTeacherNames();
        AdmissionStatuses = ["Đạt chuẩn", "Đang học", "Tạm dừng", "Hoàn thành"];
        YearFilters = new ObservableCollection<string>(["Tất cả năm", .. Students.Select(student => student.AcademicYear).Distinct().OrderByDescending(year => year)]);
        CohortFilters = new ObservableCollection<string>(["Tất cả khóa", .. Students.Select(student => student.Cohort).Distinct().OrderBy(cohort => cohort)]);
        FacultyFilters = [];
        ClassFilters = [];
        SchoolClassesViewModel.ScheduleRecords.CollectionChanged += OnClassRecordsChanged;
        UpdateFilterOptions();
        NewAssignedTeacher = TeacherNames.FirstOrDefault() ?? string.Empty;
        CreateStudentCommand = new RelayCommand(_ => CreateStudent());
        ImportExcelCommand = new RelayCommand(_ => ImportExcel());
        SaveStudentCommand = new RelayCommand(_ => SaveStudent(), _ => SelectedStudent is not null);
        ToggleArchiveCommand = new RelayCommand(_ => ToggleArchive(), _ => SelectedStudent is not null);
        CreateClassesFromRegistrationsCommand = new RelayCommand(_ => CreateClassesFromRegistrations());
        Students.CollectionChanged += (_, _) =>
        {
            ObserveVisibleStudents();
            UpdateFilterOptions();
            RefreshVisibleStudents();
        };
        ObserveVisibleStudents();
        RefreshVisibleStudents();
        _ = LoadAsync();
    }

    public static ObservableCollection<SchoolStudentRecord> StudentRecords => GetStudentRecords();
    public ObservableCollection<SchoolStudentRecord> Students { get; }
    public ObservableCollection<SchoolStudentRecord> VisibleStudents { get; }
    public ObservableCollection<string> TeacherNames { get; }
    public ObservableCollection<string> AdmissionStatuses { get; }
    public ObservableCollection<string> YearFilters { get; }
    public ObservableCollection<string> CohortFilters { get; }
    public ObservableCollection<string> FacultyFilters { get; }
    public ObservableCollection<string> ClassFilters { get; }
    public RelayCommand CreateStudentCommand { get; }
    public RelayCommand ImportExcelCommand { get; }
    public RelayCommand SaveStudentCommand { get; }
    public RelayCommand ToggleArchiveCommand { get; }
    public RelayCommand CreateClassesFromRegistrationsCommand { get; }
    public string DataNotice { get; private set; } = "Đang tải danh bạ học viên từ API...";
    public bool HasSelectedStudent => SelectedStudent is not null;
    public bool HasVisibleStudents => VisibleStudents.Count > 0;
    public bool HasNoVisibleStudents => !HasVisibleStudents;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public SchoolStudentRecord? SelectedStudent
    {
        get => _selectedStudent;
        set
        {
            if (!SetProperty(ref _selectedStudent, value))
                return;
            LoadEditFields();
            OnPropertyChanged(nameof(HasSelectedStudent));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                RefreshVisibleStudents();
        }
    }

    public string SelectedYearFilter
    {
        get => _selectedYearFilter;
        set
        {
            if (SetProperty(ref _selectedYearFilter, value))
                RefreshVisibleStudents();
        }
    }

    public string SelectedCohortFilter
    {
        get => _selectedCohortFilter;
        set
        {
            if (SetProperty(ref _selectedCohortFilter, value))
                RefreshVisibleStudents();
        }
    }

    public string SelectedFacultyFilter
    {
        get => _selectedFacultyFilter;
        set
        {
            if (SetProperty(ref _selectedFacultyFilter, value))
                RefreshVisibleStudents();
        }
    }

    public string SelectedClassFilter
    {
        get => _selectedClassFilter;
        set
        {
            if (SetProperty(ref _selectedClassFilter, value))
                RefreshVisibleStudents();
        }
    }

    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (SetProperty(ref _showArchived, value))
                RefreshVisibleStudents();
        }
    }

    public string NewStudentCode { get => _newStudentCode; set => SetProperty(ref _newStudentCode, value); }
    public string NewStudentName { get => _newStudentName; set => SetProperty(ref _newStudentName, value); }
    public string NewAssignedTeacher { get => _newAssignedTeacher; set => SetProperty(ref _newAssignedTeacher, value); }
    public string NewAcademicYear { get => _newAcademicYear; set => SetProperty(ref _newAcademicYear, value); }
    public string NewCohort { get => _newCohort; set => SetProperty(ref _newCohort, value); }
    public string NewRegisteredCourses { get => _newRegisteredCourses; set => SetProperty(ref _newRegisteredCourses, value); }
    public string EditName { get => _editName; set => SetProperty(ref _editName, value); }
    public string EditAssignedTeacher { get => _editAssignedTeacher; set => SetProperty(ref _editAssignedTeacher, value); }
    public string EditAcademicYear { get => _editAcademicYear; set => SetProperty(ref _editAcademicYear, value); }
    public string EditCohort { get => _editCohort; set => SetProperty(ref _editCohort, value); }
    public string EditAdmissionStatus { get => _editAdmissionStatus; set => SetProperty(ref _editAdmissionStatus, value); }
    public string EditRegisteredCourses { get => _editRegisteredCourses; set => SetProperty(ref _editRegisteredCourses, value); }
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    private static ObservableCollection<SchoolStudentRecord> GetStudentRecords()
    {
        if (_studentRecords is not null)
            return _studentRecords;

        _classRecords = SchoolClassesViewModel.ScheduleRecords;
        _studentRecords = new ObservableCollection<SchoolStudentRecord>(
            _classRecords
                .SelectMany(classRecord => classRecord.Students.Select(student => new
                {
                    ClassRecord = classRecord,
                    Student = student
                }))
                .GroupBy(entry => entry.Student.Id)
                .Select(group =>
                {
                    var first = group.First();
                    return new SchoolStudentRecord(
                        first.Student.Id,
                        first.Student.StudentCode,
                        first.Student.Name,
                        first.ClassRecord.Teachers.FirstOrDefault()?.Split('·')[0].Trim() ?? string.Empty,
                        "2026-2027",
                        "K2026",
                        "Đang học",
                        group.Select(entry => entry.ClassRecord.Name).Distinct(StringComparer.OrdinalIgnoreCase),
                        first.Student.Evaluations,
                        first.Student.Email);
                }));
        _studentRecords.Add(new(
            Guid.NewGuid(), "HV010", "Ngô Hà My", string.Empty, "2026-2027", "K2026",
            "Đạt chuẩn", Array.Empty<string>(), email: "ha.my@taskmind.edu.vn"));

        _studentRecords.CollectionChanged += (_, _) =>
        {
            ObserveSharedStudentRecords();
            RefreshClassRosters();
        };
        _classRecords.CollectionChanged += (_, _) =>
        {
            ObserveClassRecords();
            RefreshClassRosters();
        };
        ObserveSharedStudentRecords();
        ObserveClassRecords();
        RefreshClassRosters();
        return _studentRecords;
    }

    private static void ObserveSharedStudentRecords()
    {
        foreach (var student in _studentRecords!)
        {
            if (!ObservedStudents.Add(student))
                continue;
            student.PropertyChanged += OnStudentChanged;
            student.RegisteredCourses.CollectionChanged += (_, _) => RefreshClassRosters();
            student.Evaluations.CollectionChanged += (_, _) => RefreshClassRosters();
        }

        foreach (var student in ObservedStudents.Where(student => !_studentRecords!.Contains(student)).ToArray())
        {
            student.PropertyChanged -= OnStudentChanged;
            ObservedStudents.Remove(student);
        }
    }

    private static void ObserveClassRecords()
    {
        foreach (var record in _classRecords!)
        {
            if (ObservedClasses.Add(record))
                record.PropertyChanged += OnClassChanged;
        }

        foreach (var record in ObservedClasses.Where(record => !_classRecords!.Contains(record)).ToArray())
        {
            record.PropertyChanged -= OnClassChanged;
            ObservedClasses.Remove(record);
        }
    }

    private static void OnStudentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SchoolStudentRecord.Name) or nameof(SchoolStudentRecord.IsArchived))
            RefreshClassRosters();
    }

    private static void OnClassChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SchoolManagementRecord.Name))
            RefreshClassRosters();
    }

    private static void RefreshClassRosters()
    {
        if (_studentRecords is null || _classRecords is null)
            return;

        foreach (var classRecord in _classRecords)
        {
            var expectedStudents = _studentRecords
                .Where(student => !student.IsArchived &&
                    student.RegisteredCourses.Contains(classRecord.Name, StringComparer.OrdinalIgnoreCase))
                .Select(student => new SchoolClassStudent(
                    student.Id,
                    student.StudentCode,
                    student.Name,
                    student.Evaluations.ToArray(),
                    student.Email))
                .ToArray();

            var rosterIsCurrent = classRecord.Students.Count == expectedStudents.Length &&
                classRecord.Students.Zip(expectedStudents).All(pair =>
                    pair.First.Id == pair.Second.Id &&
                    pair.First.Name == pair.Second.Name &&
                    pair.First.StudentCode == pair.Second.StudentCode &&
                    pair.First.Evaluations.SequenceEqual(pair.Second.Evaluations));
            if (rosterIsCurrent)
                continue;

            classRecord.Students.Clear();
            foreach (var student in expectedStudents)
                classRecord.Students.Add(student);
        }
    }

    private void ObserveVisibleStudents()
    {
        foreach (var student in _observedVisibleStudents.Where(student => !Students.Contains(student)).ToArray())
        {
            student.PropertyChanged -= OnVisibleStudentChanged;
            student.RegisteredCourses.CollectionChanged -= OnStudentCoursesChanged;
            _observedVisibleStudents.Remove(student);
        }

        foreach (var student in Students)
        {
            if (_observedVisibleStudents.Add(student))
            {
                student.PropertyChanged += OnVisibleStudentChanged;
                student.RegisteredCourses.CollectionChanged += OnStudentCoursesChanged;
            }
        }
    }

    private void OnVisibleStudentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SchoolStudentRecord.AcademicYear)
            or nameof(SchoolStudentRecord.Cohort)
            or nameof(SchoolStudentRecord.AssignedTeacher))
            UpdateFilterOptions();
        RefreshVisibleStudents();
        if (ReferenceEquals(sender, SelectedStudent))
            LoadEditFields();
    }

    private void OnStudentCoursesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        UpdateFilterOptions();
        RefreshVisibleStudents();
    }

    private void OnClassRecordsChanged(
        object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        UpdateFilterOptions();
        RefreshVisibleStudents();
    }

    private void RefreshVisibleStudents()
    {
        var search = SearchText.Trim();
        var filtered = Students
            .Where(student => ShowArchived == student.IsArchived)
            .Where(student => SelectedYearFilter == "Tất cả năm" || student.AcademicYear == SelectedYearFilter)
            .Where(student => SelectedCohortFilter == "Tất cả khóa" || student.Cohort == SelectedCohortFilter)
            .Where(student => SelectedFacultyFilter == "Tất cả khoa" ||
                GetStudentFaculty(student).Equals(SelectedFacultyFilter, StringComparison.OrdinalIgnoreCase))
            .Where(student => SelectedClassFilter == "Tất cả lớp" ||
                student.RegisteredCourses.Contains(SelectedClassFilter, StringComparer.OrdinalIgnoreCase))
            .Where(student => search.Length == 0 ||
                student.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                student.StudentCode.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(student => student.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        VisibleStudents.Clear();
        foreach (var student in filtered)
            VisibleStudents.Add(student);

        if (SelectedStudent is not null && !VisibleStudents.Contains(SelectedStudent))
            SelectedStudent = null;
        if (VisibleStudents.Count == 0)
            SelectedStudent = null;
        else if (SelectedStudent is null)
            SelectedStudent = VisibleStudents[0];
        OnPropertyChanged(nameof(HasVisibleStudents));
        OnPropertyChanged(nameof(HasNoVisibleStudents));
    }

    private void CreateStudent()
    {
        if (ApiServices.OrganizationId is not null)
        {
            StatusMessage = "API ghi danh học viên yêu cầu email và endpoint POST schools/{schoolId}/student-enrollments; màn hình chỉ có mã/tên/năm/khoá nên không thể gửi dữ liệu không tương thích.";
            return;
        }
        var studentCode = NewStudentCode.Trim();
        var name = NewStudentName.Trim();
        var year = NewAcademicYear.Trim();
        var cohort = NewCohort.Trim();
        if (studentCode.Length == 0 || name.Length == 0 || year.Length == 0 || cohort.Length == 0)
        {
            StatusMessage = "Vui lòng nhập mã học viên, họ tên, năm học và khóa.";
            return;
        }
        if (Students.Any(student => student.StudentCode.Equals(studentCode, StringComparison.OrdinalIgnoreCase) &&
            student.AcademicYear == year && student.Cohort == cohort))
        {
            StatusMessage = "Mã học viên đã tồn tại trong năm học và khóa này.";
            return;
        }

        var student = new SchoolStudentRecord(
            Guid.NewGuid(),
            studentCode,
            name,
            NewAssignedTeacher == "Chưa phân công" ? string.Empty : NewAssignedTeacher,
            year,
            cohort,
            "Đạt chuẩn",
            ParseCourses(NewRegisteredCourses));
        Students.Add(student);
        NewStudentCode = string.Empty;
        NewStudentName = string.Empty;
        NewRegisteredCourses = string.Empty;
        SelectedStudent = student;
        StatusMessage = $"Đã thêm học viên “{name}” vào danh sách nguồn.";
    }

    private void ImportExcel()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Chọn tệp Excel danh sách học viên",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var importedRows = SchoolExcelImportService.ReadStudents(dialog.FileName);
            var knownKeys = new HashSet<string>(
                Students.Select(CreateStudentKey),
                StringComparer.OrdinalIgnoreCase);
            var stagedStudents = new List<SchoolStudentRecord>();
            var duplicateCount = 0;

            foreach (var row in importedRows)
            {
                var studentKey = CreateStudentKey(row.StudentCode, row.AcademicYear, row.Cohort);
                if (!knownKeys.Add(studentKey))
                {
                    duplicateCount++;
                    continue;
                }

                var assignedTeacher = string.IsNullOrWhiteSpace(row.AssignedTeacher) ||
                                      row.AssignedTeacher.Equals("Chưa phân công", StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : row.AssignedTeacher.Trim();
                if (assignedTeacher.Length > 0 &&
                    !TeacherNames.Contains(assignedTeacher, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        $"Dòng {row.RowNumber}: không tìm thấy giảng viên “{assignedTeacher}” trong danh sách.");
                }

                var admissionStatus = string.IsNullOrWhiteSpace(row.AdmissionStatus)
                    ? AdmissionStatuses[0]
                    : row.AdmissionStatus.Trim();
                if (!AdmissionStatuses.Contains(admissionStatus, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException(
                        $"Dòng {row.RowNumber}: tình trạng “{admissionStatus}” không hợp lệ. " +
                        $"Giá trị hỗ trợ: {string.Join(", ", AdmissionStatuses)}.");
                }

                stagedStudents.Add(new SchoolStudentRecord(
                    Guid.NewGuid(),
                    row.StudentCode.Trim(),
                    row.Name.Trim(),
                    assignedTeacher,
                    row.AcademicYear.Trim(),
                    row.Cohort.Trim(),
                    AdmissionStatuses.First(status =>
                        status.Equals(admissionStatus, StringComparison.OrdinalIgnoreCase)),
                    ParseCourses(row.RegisteredCourses)));
            }

            foreach (var student in stagedStudents)
                Students.Add(student);

            if (stagedStudents.Count > 0)
                SelectedStudent = stagedStudents[^1];

            StatusMessage = stagedStudents.Count == 0 && duplicateCount == 0
                ? "Tệp Excel không có học viên hợp lệ để nhập."
                : duplicateCount == 0
                    ? $"Đã nhập {stagedStudents.Count} học viên từ tệp Excel."
                    : $"Đã nhập {stagedStudents.Count} học viên; bỏ qua {duplicateCount} dòng bị trùng.";
        }
        catch (InvalidDataException exception)
        {
            StatusMessage = $"Không thể nhập Excel: {exception.Message}";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidOperationException
                or OverflowException or System.Xml.XmlException)
        {
            StatusMessage = $"Không thể nhập Excel: {exception.Message}";
        }
    }

    private static string CreateStudentKey(SchoolStudentRecord student) =>
        CreateStudentKey(student.StudentCode, student.AcademicYear, student.Cohort);

    private static string CreateStudentKey(string studentCode, string academicYear, string cohort) =>
        $"{studentCode.Trim()}|{academicYear.Trim()}|{cohort.Trim()}";

    private void SaveStudent()
    {
        var student = SelectedStudent;
        if (student is null)
            return;
        var name = EditName.Trim();
        var year = EditAcademicYear.Trim();
        var cohort = EditCohort.Trim();
        if (name.Length == 0 || year.Length == 0 || cohort.Length == 0)
        {
            StatusMessage = "Họ tên, năm học và khóa không được để trống.";
            return;
        }
        if (Students.Any(other => !ReferenceEquals(other, student) &&
            other.StudentCode.Equals(student.StudentCode, StringComparison.OrdinalIgnoreCase) &&
            other.AcademicYear == year && other.Cohort == cohort))
        {
            StatusMessage = "Mã học viên đã tồn tại trong năm học và khóa này.";
            return;
        }

        var assignedTeacher = EditAssignedTeacher == "Chưa phân công" ? string.Empty : EditAssignedTeacher;
        var admissionStatus = EditAdmissionStatus;
        var registeredCourses = ParseCourses(EditRegisteredCourses);
        student.Name = name;
        student.AssignedTeacher = assignedTeacher;
        student.AcademicYear = year;
        student.Cohort = cohort;
        student.AdmissionStatus = admissionStatus;
        student.RegisteredCourses.Clear();
        foreach (var course in registeredCourses)
            student.RegisteredCourses.Add(course);
        UpdateFilterOptions();
        StatusMessage = $"Đã cập nhật hồ sơ học viên “{name}”.";
    }

    private void ToggleArchive()
    {
        _ = ToggleArchiveAsync();
    }

    private async Task ToggleArchiveAsync()
    {
        if (SelectedStudent is null)
            return;
        var student = SelectedStudent;
        if (!student.IsArchived)
        {
            var schoolId = ApiServices.OrganizationId;
            if (schoolId is null)
            {
                StatusMessage = "Không thể vô hiệu hóa học viên: thiếu organizationId của trường.";
                return;
            }
            var response = await ApiServices.Shared.PostAsync<object>(
                $"schools/{schoolId}/students/{student.Id}/deactivation");
            if (!response.Succeeded)
            {
                StatusMessage = "Không thể vô hiệu hóa học viên: " + response.Message;
                return;
            }
            student.IsArchived = true;
            ShowArchived = true;
            StatusMessage = $"Đã vô hiệu hóa hồ sơ học viên {student.Name} qua API.";
        }
        else
        {
            StatusMessage = "API hiện không cung cấp endpoint khôi phục trạng thái hoạt động cho học viên.";
        }
    }

    private void CreateClassesFromRegistrations()
    {
        var knownClassNames = new HashSet<string>(
            SchoolClassesViewModel.ScheduleRecords.Select(record => record.Name),
            StringComparer.OrdinalIgnoreCase);
        var newCourseNames = Students
            .Where(student => !student.IsArchived)
            .SelectMany(student => student.RegisteredCourses)
            .Select(course => course.Trim())
            .Where(course => course.Length > 0 && knownClassNames.Add(course))
            .ToArray();

        foreach (var course in newCourseNames)
        {
            SchoolClassesViewModel.ScheduleRecords.Add(new SchoolManagementRecord(
                Guid.NewGuid(),
                course,
                "Lớp được hình thành từ đăng ký môn học của học viên.",
                teachers: [],
                scheduleDays: "Chưa xếp lịch",
                scheduleTime: string.Empty,
                scheduleLocation: "Chưa phân phòng"));
        }

        StatusMessage = newCourseNames.Length == 0
            ? "Không có môn đăng ký mới cần hình thành lớp."
            : $"Đã hình thành {newCourseNames.Length} lớp từ đăng ký môn học; hãy phân công giảng viên trong Quản lý lớp.";
    }

    private void LoadEditFields()
    {
        EditName = SelectedStudent?.Name ?? string.Empty;
        EditAssignedTeacher = SelectedStudent?.AssignedTeacher is { Length: > 0 } teacher
            ? teacher
            : "Chưa phân công";
        EditAcademicYear = SelectedStudent?.AcademicYear ?? string.Empty;
        EditCohort = SelectedStudent?.Cohort ?? string.Empty;
        EditAdmissionStatus = SelectedStudent?.AdmissionStatus ?? AdmissionStatuses.First();
        EditRegisteredCourses = SelectedStudent is null
            ? string.Empty
            : string.Join("; ", SelectedStudent.RegisteredCourses);
    }

    private void UpdateFilterOptions()
    {
        var selectedYear = SelectedYearFilter;
        var selectedCohort = SelectedCohortFilter;
        var selectedFaculty = SelectedFacultyFilter;
        var selectedClass = SelectedClassFilter;
        ReplaceOptions(YearFilters, ["Tất cả năm", .. Students.Select(student => student.AcademicYear).Distinct().OrderByDescending(year => year)]);
        ReplaceOptions(CohortFilters, ["Tất cả khóa", .. Students.Select(student => student.Cohort).Distinct().OrderBy(cohort => cohort)]);
        ReplaceOptions(FacultyFilters,
        [
            "Tất cả khoa",
            .. SchoolSubjectsViewModel.SubjectRecords.Select(subject => subject.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase),
            "Chưa phân công",
            "Khác"
        ]);
        ReplaceOptions(ClassFilters,
        [
            "Tất cả lớp",
            .. Students.SelectMany(student => student.RegisteredCourses)
                .Concat(SchoolClassesViewModel.ScheduleRecords.Select(record => record.Name))
                .Select(course => course.Trim())
                .Where(course => course.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(course => course, StringComparer.CurrentCultureIgnoreCase)
        ]);
        SelectedYearFilter = YearFilters.Contains(selectedYear) ? selectedYear : "Tất cả năm";
        SelectedCohortFilter = CohortFilters.Contains(selectedCohort) ? selectedCohort : "Tất cả khóa";
        SelectedFacultyFilter = FacultyFilters.Contains(selectedFaculty) ? selectedFaculty : "Tất cả khoa";
        SelectedClassFilter = ClassFilters.Contains(selectedClass) ? selectedClass : "Tất cả lớp";
    }

    private static string GetStudentFaculty(SchoolStudentRecord student)
    {
        if (!student.HasAssignedTeacher)
            return "Chưa phân công";

        return SchoolSubjectsViewModel.SubjectRecords
            .FirstOrDefault(subject => subject.SubjectTeachers.Any(teacher =>
                teacher.Name.Equals(student.AssignedTeacher, StringComparison.OrdinalIgnoreCase)))
            ?.Name ?? "Khác";
    }

    private static void ReplaceOptions(ObservableCollection<string> target, IEnumerable<string> values)
    {
        target.Clear();
        foreach (var value in values)
            target.Add(value);
    }

    private static ObservableCollection<string> GetTeacherNames()
    {
        var names = SchoolClassesViewModel.ScheduleRecords
            .SelectMany(record => record.Teachers)
            .Select(teacher => teacher.Split('·')[0].Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        names.Insert(0, "Chưa phân công");
        return new ObservableCollection<string>(names);
    }

    public sealed record StudentPage(IReadOnlyList<MemberResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record MemberResponse(Guid UserId, string DisplayName, string Email, string MemberType, string Status,
        string? DepartmentRole);

    private async Task LoadAsync()
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            DataNotice = "Không thể tải học viên: phiên đăng nhập chưa có organizationId của trường.";
            OnPropertyChanged(nameof(DataNotice));
            return;
        }

        var response = await ApiServices.Shared.GetAsync<StudentPage>(
            $"schools/{schoolId}/students?status=&page=1&pageSize=100");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API: " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }

        Students.Clear();
        foreach (var member in response.Data.Items)
        {
            Students.Add(new SchoolStudentRecord(
                member.UserId,
                member.UserId.ToString("N")[..8].ToUpperInvariant(),
                member.DisplayName,
                string.Empty,
                "Chưa có API năm học",
                "Chưa có API khóa",
                member.Status,
                Array.Empty<string>(),
                email: member.Email));
        }
        DataNotice = "DANH BẠ HỌC VIÊN TỪ API";
        OnPropertyChanged(nameof(DataNotice));
    }

    private static string[] ParseCourses(string value) =>
        value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
