using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolNominationsViewModel : ViewModelBase
{
    private readonly Guid _schoolId;
    private readonly ISchoolStudentNominationApiService _api;
    private readonly Dictionary<string, Guid> _teacherIdsByName = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NominationCompanyResponse> _companiesByLabel = new(StringComparer.Ordinal);
    private SchoolStudentRecord? _selectedStudent;
    private CompanyStudentNomination? _selectedNomination;
    private string _selectedSource = "Giảng viên đề cử";
    private string _selectedTeacher = string.Empty;
    private string _selectedPartnerCompany = string.Empty;
    private string _targetPosition = string.Empty;
    private string _skills = string.Empty;
    private string _achievement = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _studentConsentConfirmed;
    private bool _isLoaded;

    public SchoolNominationsViewModel(
        Guid schoolId, ISchoolStudentNominationApiService? api = null)
    {
        if (schoolId == Guid.Empty)
            throw new ArgumentException("Mã cơ sở đào tạo không hợp lệ.", nameof(schoolId));
        _schoolId = schoolId;
        _api = api ?? StudentNominationApiService.Shared;
        EligibleStudents = [];
        TeacherNames = [];
        NominationSources = ["Giảng viên đề cử", "Học viên tự tiến cử"];
        PartnerCompanies = [];
        Nominations = [];
        Nominations.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasNominations));
            OnPropertyChanged(nameof(HasNoNominations));
        };
        CreateNominationCommand = new AsyncRelayCommand(CreateNominationAsync);
        ForwardNominationCommand = new AsyncRelayCommand(
            ForwardNominationAsync,
            () => CanForwardSelectedNomination);
    }

    public ObservableCollection<SchoolStudentRecord> EligibleStudents { get; }
    public ObservableCollection<string> TeacherNames { get; }
    public ObservableCollection<string> NominationSources { get; }
    public ObservableCollection<string> PartnerCompanies { get; }
    public ObservableCollection<CompanyStudentNomination> Nominations { get; }
    public AsyncRelayCommand CreateNominationCommand { get; }
    public AsyncRelayCommand ForwardNominationCommand { get; }

    public string DataNotice => _isLoaded
        ? "ĐỀ CỬ VÀ XÁC NHẬN ĐỒNG Ý ĐƯỢC LƯU QUA TASKMIND API"
        : "ĐANG TẢI ĐỀ CỬ TỪ TASKMIND API";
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
        _companiesByLabel.ContainsKey(SelectedPartnerCompany);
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
            TargetPosition = string.Empty;
            Skills = string.Empty;
            Achievement = string.Empty;
        }
    }

    public CompanyStudentNomination? SelectedNomination
    {
        get => _selectedNomination;
        set
        {
            if (!SetProperty(ref _selectedNomination, value))
                return;
            OnPropertyChanged(nameof(HasSelectedNomination));
            OnPropertyChanged(nameof(HasNoSelectedNomination));
            OnPropertyChanged(nameof(IsAwaitingSchoolReview));
            OnPropertyChanged(nameof(NominationDetailsTitle));
            OnPropertyChanged(nameof(CanForwardSelectedNomination));
            CommandManager.InvalidateRequerySuggested();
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
            if (!SetProperty(ref _selectedPartnerCompany, value))
                return;
            StudentConsentConfirmed = false;
            OnPropertyChanged(nameof(CanForwardSelectedNomination));
            CommandManager.InvalidateRequerySuggested();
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
        set
        {
            if (!SetProperty(ref _studentConsentConfirmed, value))
                return;
            OnPropertyChanged(nameof(CanForwardSelectedNomination));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public async Task InitializeAsync()
    {
        if (_isLoaded)
            return;

        try
        {
            var nominationsTask = _api.ListSchoolAsync(_schoolId);
            var studentsTask = _api.ListMembersAsync(_schoolId, "students");
            var teachersTask = _api.ListMembersAsync(_schoolId, "teachers");
            var companiesTask = _api.ListCompaniesAsync(_schoolId);
            await Task.WhenAll(nominationsTask, studentsTask, teachersTask, companiesTask);

            EligibleStudents.Clear();
            foreach (var student in studentsTask.Result)
            {
                var name = string.IsNullOrWhiteSpace(student.NickName)
                    ? $"{student.FirstName} {student.LastName}".Trim()
                    : student.NickName;
                EligibleStudents.Add(new SchoolStudentRecord(
                    student.AccountId,
                    student.AccountId.ToString("N")[..8],
                    name,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    "Đang hoạt động",
                    []));
            }

            TeacherNames.Clear();
            _teacherIdsByName.Clear();
            foreach (var teacher in teachersTask.Result)
            {
                var name = string.IsNullOrWhiteSpace(teacher.NickName)
                    ? $"{teacher.FirstName} {teacher.LastName}".Trim()
                    : teacher.NickName;
                var label = AddUniqueLabel(name, teacher.AccountId, _teacherIdsByName);
                TeacherNames.Add(label);
            }

            PartnerCompanies.Clear();
            _companiesByLabel.Clear();
            foreach (var company in companiesTask.Result)
            {
                var label = AddUniqueCompanyLabel(company);
                PartnerCompanies.Add(label);
            }

            Nominations.Clear();
            foreach (var item in nominationsTask.Result)
                Nominations.Add(ToModel(item));
            SelectedStudent = EligibleStudents.FirstOrDefault();
            SelectedTeacher = TeacherNames.FirstOrDefault() ?? string.Empty;
            SelectedPartnerCompany = PartnerCompanies.FirstOrDefault() ?? string.Empty;
            SelectedNomination = Nominations.FirstOrDefault();
            StatusMessage = $"Đã tải {Nominations.Count} đề cử, {EligibleStudents.Count} học viên và {PartnerCompanies.Count} doanh nghiệp.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tải dữ liệu đề cử: {exception.Message}";
        }

        _isLoaded = true;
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
        if (IsTeacherNomination && !_teacherIdsByName.ContainsKey(SelectedTeacher))
        {
            StatusMessage = "Vui lòng chọn giảng viên đề cử.";
            return;
        }
        if (!_companiesByLabel.TryGetValue(SelectedPartnerCompany, out var company))
        {
            StatusMessage = "Vui lòng chọn doanh nghiệp nhận đề cử.";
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

        var teacherId = IsTeacherNomination ? _teacherIdsByName[SelectedTeacher] : (Guid?)null;
        var request = new CreateStudentNominationApiRequest(
            student.Id,
            teacherId,
            company.Id,
            IsTeacherNomination ? "Teacher" : "Student",
            TargetPosition.Trim(),
            Skills.Trim(),
            Achievement.Trim(),
            StudentConsentConfirmed);
        try
        {
            var nominationId = await _api.CreateAsync(_schoolId, request);
            var nominations = await _api.ListSchoolAsync(_schoolId);
            Nominations.Clear();
            foreach (var item in nominations)
                Nominations.Add(ToModel(item));
            SelectedNomination = Nominations.FirstOrDefault(item => item.Id == nominationId);
            StudentConsentConfirmed = false;
            StatusMessage = $"Đã lưu đề cử {student.Name} tới {company.Name}.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tạo đề cử: {exception.Message}";
        }
    }

    private async Task ForwardNominationAsync()
    {
        var nomination = SelectedNomination ??
                         throw new InvalidOperationException("Chưa chọn đề cử cần chuyển tiếp.");
        if (!nomination.StudentConsentConfirmed)
        {
            StatusMessage = "Không thể chia sẻ hồ sơ khi chưa có xác nhận đồng ý của học viên.";
            return;
        }
        if (!_companiesByLabel.TryGetValue(SelectedPartnerCompany, out var company))
        {
            StatusMessage = "Vui lòng chọn doanh nghiệp đối tác.";
            return;
        }

        try
        {
            await _api.ForwardAsync(_schoolId, nomination.Id, company.Id);
            var nominations = await _api.ListSchoolAsync(_schoolId);
            Nominations.Clear();
            foreach (var item in nominations)
                Nominations.Add(ToModel(item));
            SelectedNomination = Nominations.FirstOrDefault(item => item.Id == nomination.Id);
            StatusMessage = $"Đã chuyển tiếp đề cử {nomination.StudentName} cho {company.Name}.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể chuyển tiếp đề cử: {exception.Message}";
        }
    }

    private string AddUniqueCompanyLabel(NominationCompanyResponse company)
    {
        var label = company.Name;
        if (_companiesByLabel.ContainsKey(label))
            label = $"{company.Name} · {company.Id.ToString("N")[..6]}";
        _companiesByLabel.Add(label, company);
        return label;
    }

    private static string AddUniqueLabel(string name, Guid id, Dictionary<string, Guid> map)
    {
        var label = name;
        if (map.ContainsKey(label))
            label = $"{name} · {id.ToString("N")[..6]}";
        map.Add(label, id);
        return label;
    }

    private static CompanyStudentNomination ToModel(StudentNominationResponse item)
    {
        if (!Enum.TryParse<CompanyStudentNominationStatus>(item.Status, true, out var status) ||
            !Enum.IsDefined(status))
            throw new TaskMindApiException($"API trả về trạng thái đề cử không hợp lệ: {item.Status}.");
        return new CompanyStudentNomination(
            item.Id,
            item.StudentName,
            item.StudentCode,
            item.SchoolName,
            string.Empty,
            string.Empty,
            item.TargetPosition,
            item.Skills,
            item.Achievement,
            item.Source,
            item.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.CurrentCulture),
            status,
            string.IsNullOrWhiteSpace(item.DecisionReason) ? null : item.DecisionReason,
            item.TargetCompanyName,
            item.StudentConsentConfirmed);
    }
}
