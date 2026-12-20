using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolNominationsViewModel : ViewModelBase
{
    private const string InstitutionName = "Nhà trường";
    private const string DemoPartnerCompany = "Công ty Cổ phần Sao Mai";
    private readonly NotifyCollectionChangedEventHandler _sharedNominationsChanged;
    private readonly ObservableCollection<SchoolStudentRecord> _studentRecords;
    private readonly HashSet<SchoolStudentRecord> _observedStudents = [];
    private SchoolStudentRecord? _selectedStudent;
    private CompanyStudentNomination? _selectedNomination;
    private string _selectedSource = "Giảng viên đề cử";
    private string _selectedTeacher = string.Empty;
    private string _selectedPartnerCompany = DemoPartnerCompany;
    private string _targetPosition = string.Empty;
    private string _skills = string.Empty;
    private string _achievement = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _studentConsentConfirmed;
    private readonly Dictionary<string, Guid> _teacherIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Guid> _companyIds = new(StringComparer.OrdinalIgnoreCase);

    public SchoolNominationsViewModel()
    {
        _studentRecords = SchoolStudentsViewModel.StudentRecords;
        EligibleStudents = new ObservableCollection<SchoolStudentRecord>(
            _studentRecords.Where(student => !student.IsArchived));
        foreach (var student in _studentRecords)
            ObserveStudent(student);
        _studentRecords.CollectionChanged += OnStudentRecordsChanged;
        TeacherNames = new ObservableCollection<string>(
            SchoolSubjectsViewModel.SubjectRecords
                .SelectMany(subject => subject.SubjectTeachers)
                .Select(teacher => teacher.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.CurrentCulture));
        NominationSources = ["Giảng viên đề cử", "Học viên tự tiến cử"];
        PartnerCompanies = [DemoPartnerCompany];
        Nominations = new ObservableCollection<CompanyStudentNomination>(
            CompanyStudentNominationStore.Nominations.Where(IsSchoolNomination));

        CreateNominationCommand = new RelayCommand(_ => _ = CreateNominationAsync());
        ForwardNominationCommand = new RelayCommand(_ => _ = ForwardNominationAsync(), _ => CanForwardSelectedNomination);
        _sharedNominationsChanged = OnSharedNominationsChanged;
        CompanyStudentNominationStore.Nominations.CollectionChanged += _sharedNominationsChanged;
        SelectedStudent = EligibleStudents.FirstOrDefault();
        SelectedTeacher = TeacherNames.FirstOrDefault() ?? string.Empty;
        SelectedNomination = Nominations.FirstOrDefault();
        _ = LoadAsync();
    }

    public ObservableCollection<SchoolStudentRecord> EligibleStudents { get; }
    public ObservableCollection<string> TeacherNames { get; }
    public ObservableCollection<string> NominationSources { get; }
    public ObservableCollection<string> PartnerCompanies { get; }
    public ObservableCollection<CompanyStudentNomination> Nominations { get; }
    public RelayCommand CreateNominationCommand { get; }
    public RelayCommand ForwardNominationCommand { get; }

    public string DataNotice { get; private set; } = "Đang tải đề cử/đối tác/giảng viên từ API...";
    public bool IsTeacherNomination => SelectedSource == "Giảng viên đề cử";
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasNominations => Nominations.Count > 0;
    public bool HasNoNominations => !HasNominations;
    public bool HasSelectedNomination => SelectedNomination is not null;
    public bool HasNoSelectedNomination => !HasSelectedNomination;
    public bool IsAwaitingSchoolReview =>
        SelectedNomination?.Status == CompanyStudentNominationStatus.AwaitingSchoolReview;
    public string NominationDetailsTitle => IsAwaitingSchoolReview
        ? "ĐỀ CỬ CHỜ NHÀ TRƯỜNG DUYỆT"
        : "HỒ SƠ ĐÃ CHIA SẺ";
    public bool CanForwardSelectedNomination =>
        IsAwaitingSchoolReview &&
        SelectedNomination?.StudentConsentConfirmed == true &&
        !string.IsNullOrWhiteSpace(SelectedPartnerCompany);
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public SchoolStudentRecord? SelectedStudent
    {
        get => _selectedStudent;
        set
        {
            if (!SetProperty(ref _selectedStudent, value))
                return;

            StudentConsentConfirmed = false;
            if (value is null)
            {
                TargetPosition = string.Empty;
                Skills = string.Empty;
                Achievement = string.Empty;
                return;
            }

            TargetPosition = "Vị trí phù hợp với định hướng học viên";
            Skills = value.RegisteredCourseSummary == "Chưa đăng ký môn học"
                ? string.Join(", ", value.Evaluations.Select(item => item.Title).Distinct())
                : value.RegisteredCourseSummary;
            Achievement = string.Join(
                "; ",
                value.Evaluations.Take(3).Select(item => $"{item.Title}: {item.Score} ({item.Status})"));
        }
    }

    public CompanyStudentNomination? SelectedNomination
    {
        get => _selectedNomination;
        set
        {
            if (SetProperty(ref _selectedNomination, value))
            {
                OnPropertyChanged(nameof(HasSelectedNomination));
                OnPropertyChanged(nameof(HasNoSelectedNomination));
                OnPropertyChanged(nameof(IsAwaitingSchoolReview));
                OnPropertyChanged(nameof(NominationDetailsTitle));
                OnPropertyChanged(nameof(CanForwardSelectedNomination));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string SelectedSource
    {
        get => _selectedSource;
        set
        {
            if (SetProperty(ref _selectedSource, value))
                OnPropertyChanged(nameof(IsTeacherNomination));
        }
    }

    public string SelectedTeacher
    {
        get => _selectedTeacher;
        set => SetProperty(ref _selectedTeacher, value);
    }

    public string SelectedPartnerCompany
    {
        get => _selectedPartnerCompany;
        set
        {
            if (SetProperty(ref _selectedPartnerCompany, value))
            {
                StudentConsentConfirmed = false;
                OnPropertyChanged(nameof(CanForwardSelectedNomination));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string TargetPosition
    {
        get => _targetPosition;
        set => SetProperty(ref _targetPosition, value);
    }

    public string Skills
    {
        get => _skills;
        set => SetProperty(ref _skills, value);
    }

    public string Achievement
    {
        get => _achievement;
        set => SetProperty(ref _achievement, value);
    }

    public bool StudentConsentConfirmed
    {
        get => _studentConsentConfirmed;
        set => SetProperty(ref _studentConsentConfirmed, value);
    }

    public sealed record MemberPage(IReadOnlyList<MemberResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record MemberResponse(Guid UserId, string DisplayName, string Email, string MemberType, string Status,
        string? DepartmentRole);
    public sealed record CompanyPage(IReadOnlyList<CompanyResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record CompanyResponse(Guid Id, string Name);
    public sealed record NominationPage(IReadOnlyList<NominationResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record NominationResponse(Guid Id, Guid StudentId, string StudentName, Guid? CompanyId,
        string? CompanyName, string Status, string Message, DateTimeOffset CreatedAt);

    private async Task LoadAsync()
    {
        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            DataNotice = "Không thể tải đề cử: thiếu organizationId của trường.";
            OnPropertyChanged(nameof(DataNotice));
            return;
        }

        var teachers = await ApiServices.Shared.GetAsync<MemberPage>(
            $"schools/{schoolId}/teachers?status=&page=1&pageSize=100");
        if (teachers.Succeeded && teachers.Data is not null)
        {
            TeacherNames.Clear();
            _teacherIds.Clear();
            foreach (var teacher in teachers.Data.Items)
            {
                TeacherNames.Add(teacher.DisplayName);
                _teacherIds[teacher.DisplayName] = teacher.UserId;
            }
            SelectedTeacher = TeacherNames.FirstOrDefault() ?? string.Empty;
        }

        var companies = await ApiServices.Shared.GetAsync<CompanyPage>(
            $"schools/{schoolId}/nomination-companies?page=1&pageSize=100");
        if (companies.Succeeded && companies.Data is not null)
        {
            PartnerCompanies.Clear();
            _companyIds.Clear();
            foreach (var company in companies.Data.Items)
            {
                PartnerCompanies.Add(company.Name);
                _companyIds[company.Name] = company.Id;
            }
            SelectedPartnerCompany = PartnerCompanies.FirstOrDefault() ?? string.Empty;
        }

        var nominations = await ApiServices.Shared.GetAsync<NominationPage>(
            $"schools/{schoolId}/student-nominations");
        if (!nominations.Succeeded || nominations.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI ĐỀ CỬ TỪ API: " + nominations.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        Nominations.Clear();
        foreach (var item in nominations.Data.Items)
        {
            var status = item.Status switch
            {
                "InterviewInvited" => CompanyStudentNominationStatus.InterviewInvited,
                "Rejected" => CompanyStudentNominationStatus.Rejected,
                "Pending" => CompanyStudentNominationStatus.Pending,
                _ => CompanyStudentNominationStatus.AwaitingSchoolReview
            };
            Nominations.Add(new CompanyStudentNomination(
                item.Id,
                item.StudentName,
                item.StudentId.ToString("N")[..8].ToUpperInvariant(),
                InstitutionName,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                SelectedTeacher,
                item.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy"),
                status,
                item.Message,
                item.CompanyName,
                true));
        }
        DataNotice = "DỮ LIỆU ĐỀ CỬ TỪ API";
        OnPropertyChanged(nameof(DataNotice));
    }

    private async Task CreateNominationAsync()
    {
        var student = SelectedStudent;
        if (student is null)
        {
            StatusMessage = "Vui lòng chọn học viên cần đề cử.";
            return;
        }

        if (SelectedSource == "Giảng viên đề cử" && string.IsNullOrWhiteSpace(SelectedTeacher))
        {
            StatusMessage = "Vui lòng chọn giảng viên đề cử.";
            return;
        }

        if (string.IsNullOrWhiteSpace(SelectedPartnerCompany))
        {
            StatusMessage = "Vui lòng chọn doanh nghiệp hợp tác.";
            return;
        }

        if (string.IsNullOrWhiteSpace(TargetPosition) ||
            string.IsNullOrWhiteSpace(Skills) ||
            string.IsNullOrWhiteSpace(Achievement))
        {
            StatusMessage = "Vui lòng nhập vị trí phù hợp, kỹ năng và nhận xét/thành tích.";
            return;
        }

        if (!StudentConsentConfirmed)
        {
            StatusMessage = "Chưa thể chia sẻ: cần xác nhận học viên đã đồng ý gửi thông tin cho doanh nghiệp.";
            return;
        }

        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            StatusMessage = "Không thể tạo đề cử: thiếu organizationId của trường.";
            return;
        }
        if (!_companyIds.TryGetValue(SelectedPartnerCompany, out var companyId))
        {
            StatusMessage = "Không thể tạo đề cử: doanh nghiệp chưa tải được từ API.";
            return;
        }
        Guid? teacherId = null;
        if (IsTeacherNomination)
        {
            if (!_teacherIds.TryGetValue(SelectedTeacher, out var id))
            {
                StatusMessage = "Không thể tạo đề cử: giảng viên chưa tải được từ API.";
                return;
            }
            teacherId = id;
        }
        var response = await ApiServices.Shared.PostAsync<NominationResponse>(
            $"schools/{schoolId}/student-nominations",
            new
            {
                studentId = student.Id,
                companyId,
                source = SelectedSource,
                teacherId,
                targetPosition = TargetPosition.Trim(),
                skills = Skills.Trim(),
                achievement = Achievement.Trim(),
                studentConsentConfirmed = true
            });
        if (!response.Succeeded || response.Data is null)
        {
            StatusMessage = "Không thể tạo đề cử: " + response.Message;
            return;
        }
        await LoadAsync();
        SelectedNomination = Nominations.FirstOrDefault(item => item.Id == response.Data.Id);
        StudentConsentConfirmed = false;
        StatusMessage = $"Đã gửi đề cử {student.Name} tới {SelectedPartnerCompany} qua API.";
    }

    private async Task ForwardNominationAsync()
    {
        var nomination = SelectedNomination ??
                         throw new InvalidOperationException("Chưa chọn đề cử cần chuyển tiếp.");
        if (nomination.Status != CompanyStudentNominationStatus.AwaitingSchoolReview)
        {
            StatusMessage = "Chỉ có thể chuyển tiếp đề cử đang chờ nhà trường xem xét.";
            return;
        }
        if (!nomination.StudentConsentConfirmed)
        {
            StatusMessage = "Không thể chia sẻ hồ sơ khi chưa có xác nhận đồng ý của học viên.";
            return;
        }
        if (string.IsNullOrWhiteSpace(SelectedPartnerCompany))
        {
            StatusMessage = "Vui lòng chọn doanh nghiệp đối tác.";
            return;
        }

        var schoolId = ApiServices.OrganizationId;
        if (schoolId is null)
        {
            StatusMessage = "Không thể chuyển đề cử: thiếu organizationId của trường.";
            return;
        }
        if (!_companyIds.TryGetValue(SelectedPartnerCompany, out var companyId))
        {
            StatusMessage = "Không thể chuyển đề cử: doanh nghiệp chưa tải được từ API.";
            return;
        }
        var response = await ApiServices.Shared.PostAsync<NominationResponse>(
            $"schools/{schoolId}/student-nominations/{nomination.Id}/forward",
            new { companyId });
        if (!response.Succeeded)
        {
            StatusMessage = "Không thể chuyển đề cử: " + response.Message;
            return;
        }
        await LoadAsync();
        SelectedNomination = Nominations.FirstOrDefault(item => item.Id == nomination.Id);
        StatusMessage = $"Đã chuyển đề cử {nomination.StudentName} cho {SelectedPartnerCompany} xem xét qua API.";
    }

    private bool IsSchoolNomination(CompanyStudentNomination nomination) =>
        nomination.InstitutionName == InstitutionName;

    private void OnStudentRecordsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var student in _observedStudents.ToArray())
                student.PropertyChanged -= OnStudentChanged;
            _observedStudents.Clear();
            EligibleStudents.Clear();
            foreach (var student in _studentRecords)
                AddStudent(student);
        }
        else
        {
            if (args.OldItems is not null)
            {
                foreach (SchoolStudentRecord student in args.OldItems)
                {
                    student.PropertyChanged -= OnStudentChanged;
                    _observedStudents.Remove(student);
                    RemoveStudent(student);
                }
            }

            if (args.NewItems is not null)
            {
                foreach (SchoolStudentRecord student in args.NewItems)
                    AddStudent(student);
            }
        }

        if (SelectedStudent is not null && !EligibleStudents.Contains(SelectedStudent))
            SelectedStudent = null;
        if (SelectedStudent is null)
            SelectedStudent = EligibleStudents.FirstOrDefault();
    }

    private void AddStudent(SchoolStudentRecord student)
    {
        ObserveStudent(student);
        if (!student.IsArchived && !EligibleStudents.Contains(student))
            EligibleStudents.Add(student);
    }

    private void RemoveStudent(SchoolStudentRecord student)
    {
        if (ReferenceEquals(SelectedStudent, student))
            SelectedStudent = null;
        EligibleStudents.Remove(student);
    }

    private void ObserveStudent(SchoolStudentRecord student)
    {
        if (_observedStudents.Add(student))
            student.PropertyChanged += OnStudentChanged;
    }

    private void OnStudentChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(SchoolStudentRecord.IsArchived) ||
            sender is not SchoolStudentRecord student)
            return;

        if (student.IsArchived)
            RemoveStudent(student);
        else if (!EligibleStudents.Contains(student))
            EligibleStudents.Add(student);

        if (SelectedStudent is null)
            SelectedStudent = EligibleStudents.FirstOrDefault();
    }

    private void OnSharedNominationsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Add && args.NewItems is not null)
        {
            foreach (CompanyStudentNomination nomination in args.NewItems)
            {
                if (IsSchoolNomination(nomination))
                {
                    Nominations.Add(nomination);
                    SelectedNomination = nomination;
                }
            }
        }
        else if (args.Action == NotifyCollectionChangedAction.Replace &&
                 args.NewItems is not null &&
                 args.OldItems is not null)
        {
            for (var index = 0; index < args.NewItems.Count; index++)
            {
                var updated = (CompanyStudentNomination)args.NewItems[index]!;
                if (!IsSchoolNomination(updated))
                    continue;

                for (var currentIndex = 0; currentIndex < Nominations.Count; currentIndex++)
                {
                    if (Nominations[currentIndex].Id != updated.Id)
                        continue;

                    Nominations[currentIndex] = updated;
                    if (SelectedNomination?.Id == updated.Id)
                        SelectedNomination = updated;
                    break;
                }
            }
        }

        OnPropertyChanged(nameof(HasNominations));
        OnPropertyChanged(nameof(HasNoNominations));
    }
}
