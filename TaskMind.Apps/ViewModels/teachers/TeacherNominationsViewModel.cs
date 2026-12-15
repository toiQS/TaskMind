using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherNominationsViewModel : ViewModelBase
{
    private readonly Guid _teacherId;
    private readonly Guid _schoolId;
    private readonly ITeacherStudentNominationApiService _api;
    private SchoolStudentRecord? _selectedStudent;
    private CompanyStudentNomination? _selectedNomination;
    private string _targetPosition = string.Empty;
    private string _skills = string.Empty;
    private string _achievement = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _studentConsentConfirmed;
    private bool _isLoaded;

    public TeacherNominationsViewModel() : this(Guid.Empty, Guid.Empty)
    {
    }

    public TeacherNominationsViewModel(
        Guid teacherId,
        Guid schoolId,
        ITeacherStudentNominationApiService? api = null)
    {
        _teacherId = teacherId;
        _schoolId = schoolId;
        _api = api ?? StudentNominationApiService.Shared;
        EligibleStudents = [];
        Nominations = [];
        Nominations.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasNominations));
            OnPropertyChanged(nameof(HasNoNominations));
        };
        SubmitNominationCommand = new AsyncRelayCommand(SubmitNominationAsync);
    }

    public ObservableCollection<SchoolStudentRecord> EligibleStudents { get; }
    public ObservableCollection<CompanyStudentNomination> Nominations { get; }
    public AsyncRelayCommand SubmitNominationCommand { get; }
    public string DataNotice => _isLoaded
        ? "ĐỀ CỬ VÀ XÁC NHẬN ĐỒNG Ý ĐƯỢC LƯU QUA TASKMIND API"
        : "ĐANG TẢI HỌC VIÊN ĐƯỢC PHÂN CÔNG VÀ ĐỀ CỬ TỪ TASKMIND API";
    public bool HasEligibleStudents => EligibleStudents.Count > 0;
    public bool HasNoEligibleStudents => !HasEligibleStudents;
    public bool HasNominations => Nominations.Count > 0;
    public bool HasNoNominations => !HasNominations;
    public bool HasSelectedNomination => SelectedNomination is not null;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public SchoolStudentRecord? SelectedStudent
    {
        get => _selectedStudent;
        set
        {
            if (!SetProperty(ref _selectedStudent, value))
                return;
            if (value is not null)
            {
                TargetPosition = string.Empty;
                Skills = string.Empty;
                Achievement = string.Empty;
            }
        }
    }

    public CompanyStudentNomination? SelectedNomination
    {
        get => _selectedNomination;
        set
        {
            if (SetProperty(ref _selectedNomination, value))
                OnPropertyChanged(nameof(HasSelectedNomination));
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
        if (_teacherId == Guid.Empty || _schoolId == Guid.Empty)
        {
            StatusMessage = "Không xác định được tài khoản giảng viên hoặc cơ sở đào tạo.";
            _isLoaded = true;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }

        try
        {
            var candidatesTask = _api.ListCandidatesAsync(_schoolId, _teacherId);
            var nominationsTask = _api.ListTeacherAsync(_schoolId);
            await Task.WhenAll(candidatesTask, nominationsTask);

            EligibleStudents.Clear();
            foreach (var candidate in candidatesTask.Result)
            {
                EligibleStudents.Add(new SchoolStudentRecord(
                    candidate.StudentId,
                    candidate.StudentCode,
                    candidate.StudentName,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    "Đang hoạt động",
                    []));
            }

            Nominations.Clear();
            foreach (var nomination in nominationsTask.Result)
                Nominations.Add(ToModel(nomination));

            SelectedStudent = EligibleStudents.FirstOrDefault();
            SelectedNomination = Nominations.FirstOrDefault();
            StatusMessage = $"Đã tải {EligibleStudents.Count} học viên được phân công và {Nominations.Count} đề cử.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tải dữ liệu đề cử: {exception.Message}";
        }

        _isLoaded = true;
        OnPropertyChanged(nameof(DataNotice));
        OnPropertyChanged(nameof(HasEligibleStudents));
        OnPropertyChanged(nameof(HasNoEligibleStudents));
    }

    private async Task SubmitNominationAsync()
    {
        var student = SelectedStudent;
        if (student is null)
        {
            StatusMessage = "Hiện chưa có học viên nào được nhà trường phân công cho bạn.";
            return;
        }

        var position = TargetPosition.Trim();
        var skills = Skills.Trim();
        var achievement = Achievement.Trim();
        if (position.Length == 0 || skills.Length == 0 || achievement.Length == 0)
        {
            StatusMessage = "Vui lòng nhập vị trí cụ thể, kỹ năng liên quan và nhận xét/thành tích.";
            return;
        }
        if (!StudentConsentConfirmed)
        {
            StatusMessage = "Cần xác nhận học viên đã đồng ý chia sẻ hồ sơ với nhà trường và đối tác.";
            return;
        }

        var request = new CreateStudentNominationApiRequest(
            student.Id,
            _teacherId,
            null,
            "Teacher",
            position,
            skills,
            achievement,
            true);
        try
        {
            var nominationId = await _api.CreateAsync(_schoolId, request);
            var nominations = await _api.ListTeacherAsync(_schoolId);
            Nominations.Clear();
            foreach (var nomination in nominations)
                Nominations.Add(ToModel(nomination));
            SelectedNomination = Nominations.FirstOrDefault(item => item.Id == nominationId);
            StudentConsentConfirmed = false;
            StatusMessage = $"Đã gửi đề cử {student.Name} cho vị trí {position} tới nhà trường xem xét.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tạo đề cử: {exception.Message}";
        }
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
            "Giảng viên đề cử",
            item.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.CurrentCulture),
            status,
            string.IsNullOrWhiteSpace(item.DecisionReason) ? null : item.DecisionReason,
            item.TargetCompanyName,
            item.StudentConsentConfirmed);
    }
}
