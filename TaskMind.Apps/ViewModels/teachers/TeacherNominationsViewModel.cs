using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherNominationsViewModel : ViewModelBase
{
    private readonly ObservableCollection<SchoolStudentRecord> _studentRecords;
    private readonly HashSet<SchoolStudentRecord> _observedStudents = [];
    private readonly NotifyCollectionChangedEventHandler _sharedNominationsChanged;
    private SchoolStudentRecord? _selectedStudent;
    private CompanyStudentNomination? _selectedNomination;
    private string _targetPosition = string.Empty;
    private string _skills = string.Empty;
    private string _achievement = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _studentConsentConfirmed;

    public TeacherNominationsViewModel()
    {
        _studentRecords = SchoolStudentsViewModel.StudentRecords;
        EligibleStudents = [];
        Nominations = new ObservableCollection<CompanyStudentNomination>(
            CompanyStudentNominationStore.Nominations.Where(IsCurrentTeacherNomination));
        _studentRecords.CollectionChanged += (_, _) => RefreshEligibleStudents();
        _sharedNominationsChanged = OnSharedNominationsChanged;
        CompanyStudentNominationStore.Nominations.CollectionChanged += _sharedNominationsChanged;
        SubmitNominationCommand = new RelayCommand(_ => SubmitNomination());
        SelectedStudent = EligibleStudents.FirstOrDefault();
        SelectedNomination = Nominations.FirstOrDefault();
        RefreshEligibleStudents();
    }

    public ObservableCollection<SchoolStudentRecord> EligibleStudents { get; }
    public ObservableCollection<CompanyStudentNomination> Nominations { get; }
    public RelayCommand SubmitNominationCommand { get; }
    public string TeacherName => TeacherDashboardViewModel.PreviewTeacherName;
    public string DataNotice =>
        "Đề cử được gửi tới nhà trường để xem xét; nhà trường chuyển tiếp hồ sơ tới đối tác. Dữ liệu xem trước, chưa kết nối API.";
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
                Skills = value.RegisteredCourseSummary == "Chưa đăng ký môn học"
                    ? string.Join(", ", value.Evaluations.Select(item => item.Title).Distinct())
                    : value.RegisteredCourseSummary;
                Achievement = string.Join(
                    "; ",
                    value.Evaluations.Take(3).Select(item => $"{item.Title}: {item.Score} ({item.Status})"));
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

    private void RefreshEligibleStudents()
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

        var eligible = _studentRecords
            .Where(student => !student.IsArchived &&
                string.Equals(student.AssignedTeacher.Trim(), TeacherName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(student => student.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
        EligibleStudents.Clear();
        foreach (var student in eligible)
            EligibleStudents.Add(student);

        if (SelectedStudent is null || !EligibleStudents.Contains(SelectedStudent))
            SelectedStudent = EligibleStudents.FirstOrDefault();
        OnPropertyChanged(nameof(HasEligibleStudents));
        OnPropertyChanged(nameof(HasNoEligibleStudents));
    }

    private void OnStudentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SchoolStudentRecord.AssignedTeacher) or nameof(SchoolStudentRecord.IsArchived))
            RefreshEligibleStudents();
    }

    private void SubmitNomination()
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
        if (CompanyStudentNominationStore.Nominations.Any(item =>
                IsCurrentTeacherNomination(item) &&
                item.StudentCode.Equals(student.StudentCode, StringComparison.OrdinalIgnoreCase) &&
                item.TargetPosition.Equals(position, StringComparison.OrdinalIgnoreCase) &&
                item.Status != CompanyStudentNominationStatus.Rejected))
        {
            StatusMessage = "Học viên này đã có đề cử còn hiệu lực cho vị trí đó.";
            return;
        }

        var nomination = new CompanyStudentNomination(
            $"TEACHER-NOM-{Guid.NewGuid():N}",
            student.Name,
            student.StudentCode,
            "Nhà trường",
            student.Cohort,
            student.AcademicYear,
            position,
            skills,
            achievement,
            $"{TeacherName} · Giảng viên đề cử",
            DateTime.Now.ToString("dd/MM/yyyy"),
            CompanyStudentNominationStatus.AwaitingSchoolReview,
            StudentConsentConfirmed: true);
        CompanyStudentNominationStore.Nominations.Add(nomination);
        SelectedNomination = nomination;
        StudentConsentConfirmed = false;
        StatusMessage = $"Đã gửi đề cử {student.Name} cho vị trí {position} tới nhà trường xem xét.";
    }

    private bool IsCurrentTeacherNomination(CompanyStudentNomination nomination) =>
        nomination.NominatedBy.StartsWith($"{TeacherName} · ", StringComparison.OrdinalIgnoreCase);

    private void OnSharedNominationsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Add && args.NewItems is not null)
        {
            foreach (CompanyStudentNomination nomination in args.NewItems)
            {
                if (!IsCurrentTeacherNomination(nomination))
                    continue;
                Nominations.Add(nomination);
                SelectedNomination = nomination;
            }
        }
        else if (args.Action == NotifyCollectionChangedAction.Replace &&
                 args.NewItems is not null &&
                 args.OldItems is not null)
        {
            for (var index = 0; index < args.NewItems.Count; index++)
            {
                var updated = (CompanyStudentNomination)args.NewItems[index]!;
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
