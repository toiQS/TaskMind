using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherStudentsViewModel : ViewModelBase
{
    private readonly ObservableCollection<SchoolStudentRecord> _studentRecords;
    private readonly HashSet<SchoolStudentRecord> _observedStudents = [];
    private SchoolStudentRecord? _selectedStudent;
    private string _searchText = string.Empty;
    private string _selectedYear = "Tất cả năm";
    private string _editMentorStatus = string.Empty;
    private string _editTeacherNotes = string.Empty;
    private string _statusMessage = string.Empty;
    private ObservableCollection<SchoolStudentEvaluation>? _observedEvaluations;

    public TeacherStudentsViewModel()
    {
        _studentRecords = SchoolStudentsViewModel.StudentRecords;
        Students = [];
        VisibleStudents = [];
        AcademicYears = new ObservableCollection<string>(
            ["Tất cả năm", .. _studentRecords.Select(student => student.AcademicYear).Distinct().OrderByDescending(year => year)]);
        MentorStatuses = ["Đang phụ trách", "Hoàn thành", "Tạm dừng"];
        Students.CollectionChanged += (_, _) => RefreshVisibleStudents();
        _studentRecords.CollectionChanged += (_, _) =>
        {
            ObserveStudents();
            RefreshVisibleStudents();
            _ = LoadAsync();
        };
        SaveManagementCommand = new RelayCommand(_ => SaveManagement(), _ => SelectedStudent is not null);
        ObserveStudents();
        RefreshVisibleStudents();
    }

    public ObservableCollection<SchoolStudentRecord> Students { get; }
    public ObservableCollection<SchoolStudentRecord> VisibleStudents { get; }
    public ObservableCollection<string> AcademicYears { get; }
    public ObservableCollection<string> MentorStatuses { get; }
    public RelayCommand SaveManagementCommand { get; }
    public string DataNotice { get; private set; } = "Không có endpoint theo giáo viên; đang tải danh bạ học viên theo schoolId/API nếu có.";
    public string TeacherName => TeacherDashboardViewModel.PreviewTeacherName;
    public bool HasSelectedStudent => SelectedStudent is not null;
    public bool HasNoStudents => VisibleStudents.Count == 0;
    public bool HasEvaluations => SelectedStudent?.Evaluations.Count > 0;
    public bool HasNoEvaluations => !HasEvaluations;

    public SchoolStudentRecord? SelectedStudent
    {
        get => _selectedStudent;
        set
        {
            if (!SetProperty(ref _selectedStudent, value))
                return;
            if (_observedEvaluations is not null)
                _observedEvaluations.CollectionChanged -= OnSelectedEvaluationsChanged;
            _observedEvaluations = value?.Evaluations;
            if (_observedEvaluations is not null)
                _observedEvaluations.CollectionChanged += OnSelectedEvaluationsChanged;
            LoadEditFields();
            OnPropertyChanged(nameof(HasSelectedStudent));
            OnPropertyChanged(nameof(HasEvaluations));
            OnPropertyChanged(nameof(HasNoEvaluations));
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

    public string SelectedYear
    {
        get => _selectedYear;
        set
        {
            if (SetProperty(ref _selectedYear, value))
                RefreshVisibleStudents();
        }
    }

    public string EditMentorStatus
    {
        get => _editMentorStatus;
        set => SetProperty(ref _editMentorStatus, value);
    }

    public string EditTeacherNotes
    {
        get => _editTeacherNotes;
        set => SetProperty(ref _editTeacherNotes, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private void ObserveStudents()
    {
        foreach (var student in _observedStudents.Where(student => !_studentRecords.Contains(student)).ToArray())
        {
            student.PropertyChanged -= OnStudentChanged;
            _observedStudents.Remove(student);
        }

        foreach (var student in _studentRecords)
        {
            if (_observedStudents.Add(student))
                student.PropertyChanged += OnStudentChanged;
        }

        Students.Clear();
        foreach (var student in _studentRecords.Where(IsAssignedToCurrentTeacher))
            Students.Add(student);
        UpdateAcademicYears();
    }

    private static bool IsAssignedToCurrentTeacher(SchoolStudentRecord student) =>
        ApiServices.OrganizationId is not null
            ? !student.IsArchived
            : !student.IsArchived &&
              string.Equals(
                  student.AssignedTeacher.Trim(),
                  TeacherDashboardViewModel.PreviewTeacherName,
                  StringComparison.OrdinalIgnoreCase);

    private void OnStudentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SchoolStudentRecord.AssignedTeacher) or
            nameof(SchoolStudentRecord.IsArchived))
        {
            ObserveStudents();
        }
        else if (e.PropertyName == nameof(SchoolStudentRecord.AcademicYear))
        {
            UpdateAcademicYears();
            RefreshVisibleStudents();
        }
        else
        {
            RefreshVisibleStudents();
        }

        if (ReferenceEquals(sender, SelectedStudent))
        {
            LoadEditFields();
            OnPropertyChanged(nameof(HasEvaluations));
            OnPropertyChanged(nameof(HasNoEvaluations));
        }
    }

    private void OnSelectedEvaluationsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasEvaluations));
        OnPropertyChanged(nameof(HasNoEvaluations));
    }

    private void UpdateAcademicYears()
    {
        var selectedYear = SelectedYear;
        string[] years = ["Tất cả năm", .. Students.Select(student => student.AcademicYear)
            .Distinct()
            .OrderByDescending(year => year)];
        AcademicYears.Clear();
        foreach (var year in years)
            AcademicYears.Add(year);
        if (!AcademicYears.Contains(selectedYear))
            SelectedYear = "Tất cả năm";
    }

    private void RefreshVisibleStudents()
    {
        var search = SearchText.Trim();
        var filtered = Students
            .Where(student => SelectedYear == "Tất cả năm" || student.AcademicYear == SelectedYear)
            .Where(student => search.Length == 0 ||
                student.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                student.StudentCode.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                student.Cohort.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(student => student.AcademicYear, StringComparer.Ordinal)
            .ThenBy(student => student.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        VisibleStudents.Clear();
        foreach (var student in filtered)
            VisibleStudents.Add(student);

        if (SelectedStudent is not null && !VisibleStudents.Contains(SelectedStudent))
            SelectedStudent = null;
        if (SelectedStudent is null && VisibleStudents.Count > 0)
            SelectedStudent = VisibleStudents[0];
        OnPropertyChanged(nameof(HasNoStudents));
    }

    private void SaveManagement()
    {
        if (SelectedStudent is null)
            return;
        if (string.IsNullOrWhiteSpace(EditMentorStatus))
        {
            StatusMessage = "Vui lòng chọn tình trạng phụ trách học viên.";
            return;
        }

        var student = SelectedStudent;
        var notes = EditTeacherNotes.Trim();
        var mentorStatus = EditMentorStatus;
        student.MentorStatus = mentorStatus;
        student.TeacherNotes = notes;
        StatusMessage = $"Đã cập nhật ghi chú quản lý cho {student.Name}.";
    }

    private void LoadEditFields()
    {
        EditMentorStatus = SelectedStudent?.MentorStatus ?? MentorStatuses.First();
        EditTeacherNotes = SelectedStudent?.TeacherNotes ?? string.Empty;
    }

    public sealed record StudentPage(IReadOnlyList<MemberResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record MemberResponse(Guid UserId, string DisplayName, string Email, string MemberType, string Status,
        string? DepartmentRole);

    private async Task LoadAsync()
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            DataNotice = "Không thể tải học viên: thiếu organizationId của trường.";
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
        _studentRecords.Clear();
        foreach (var member in response.Data.Items)
        {
            _studentRecords.Add(new SchoolStudentRecord(
                member.UserId,
                member.UserId.ToString("N")[..8].ToUpperInvariant(),
                member.DisplayName,
                string.Empty,
                string.Empty,
                string.Empty,
                member.Status,
                Array.Empty<string>(),
                email: member.Email));
        }
        DataNotice = "Danh bạ học viên từ API; phân công giảng viên theo học viên không có trường trong endpoint.";
        OnPropertyChanged(nameof(DataNotice));
    }
}
