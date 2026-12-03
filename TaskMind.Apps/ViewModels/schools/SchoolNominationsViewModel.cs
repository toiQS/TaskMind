using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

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

        CreateNominationCommand = new RelayCommand(_ => CreateNomination());
        ForwardNominationCommand = new RelayCommand(_ => ForwardNomination(), _ => CanForwardSelectedNomination);
        _sharedNominationsChanged = OnSharedNominationsChanged;
        CompanyStudentNominationStore.Nominations.CollectionChanged += _sharedNominationsChanged;
        SelectedStudent = EligibleStudents.FirstOrDefault();
        SelectedTeacher = TeacherNames.FirstOrDefault() ?? string.Empty;
        SelectedNomination = Nominations.FirstOrDefault();
    }

    public ObservableCollection<SchoolStudentRecord> EligibleStudents { get; }
    public ObservableCollection<string> TeacherNames { get; }
    public ObservableCollection<string> NominationSources { get; }
    public ObservableCollection<string> PartnerCompanies { get; }
    public ObservableCollection<CompanyStudentNomination> Nominations { get; }
    public RelayCommand CreateNominationCommand { get; }
    public RelayCommand ForwardNominationCommand { get; }

    public string DataNotice =>
        "Đề cử chỉ được chia sẻ với doanh nghiệp sau khi xác nhận học viên đã đồng ý. Dữ liệu xem trước, chưa kết nối API.";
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

    private void CreateNomination()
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

        if (CompanyStudentNominationStore.Nominations.Any(item =>
                item.InstitutionName == InstitutionName &&
                item.StudentCode.Equals(student.StudentCode, StringComparison.OrdinalIgnoreCase) &&
                item.TargetCompanyLabel.Equals(SelectedPartnerCompany, StringComparison.OrdinalIgnoreCase) &&
                item.Status != CompanyStudentNominationStatus.Rejected))
        {
            StatusMessage = "Học viên này đã có đề cử còn hiệu lực tới doanh nghiệp đã chọn.";
            return;
        }

        var nominatedBy = IsTeacherNomination
            ? $"{SelectedTeacher.Trim()} · Giảng viên đề cử"
            : $"{student.Name} · Học viên tự tiến cử";
        var nomination = new CompanyStudentNomination(
            $"SCHOOL-NOM-{Guid.NewGuid():N}",
            student.Name,
            student.StudentCode,
            InstitutionName,
            student.Cohort,
            student.AcademicYear,
            TargetPosition.Trim(),
            Skills.Trim(),
            Achievement.Trim(),
            nominatedBy,
            DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            CompanyStudentNominationStatus.Pending,
            TargetCompanyName: SelectedPartnerCompany,
            StudentConsentConfirmed: true);

        CompanyStudentNominationStore.Nominations.Add(nomination);
        SelectedNomination = nomination;
        StudentConsentConfirmed = false;
        StatusMessage = $"Đã gửi đề cử {student.Name} tới {SelectedPartnerCompany}; doanh nghiệp có thể xem xét trong mục Đề cử học viên.";
    }

    private void ForwardNomination()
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

        var index = CompanyStudentNominationStore.Nominations.IndexOf(nomination);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy đề cử {nomination.Id}.");

        var forwarded = nomination with
        {
            TargetCompanyName = SelectedPartnerCompany.Trim(),
            Status = CompanyStudentNominationStatus.Pending
        };
        CompanyStudentNominationStore.Nominations[index] = forwarded;
        SelectedNomination = forwarded;
        StatusMessage = $"Đã chuyển đề cử {nomination.StudentName} cho {SelectedPartnerCompany} xem xét.";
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
