using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyTrainingViewModel : ViewModelBase
{
    private readonly bool _canReview;
    private readonly bool _canCreate;
    private readonly bool _canAssign;
    private string _title = string.Empty;
    private string _topic = string.Empty;
    private string _requirements = string.Empty;
    private string _notice = "Dữ liệu minh họa — thay đổi chỉ tồn tại trong phiên chạy này.";
    private CompanyTrainingProgram? _selectedProgram;
    private bool _isDetailsOpen;

    public CompanyTrainingViewModel(
        IEnumerable<CompanyProject> projects,
        string creatorName,
        bool canCreate,
        bool canReview,
        bool canAssign)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentException.ThrowIfNullOrWhiteSpace(creatorName);
        _canCreate = canCreate;
        _canReview = canReview;
        _canAssign = canAssign;
        CreatorName = creatorName;
        Programs = CompanyTrainingWorkspace.Programs;

        Projects = new ObservableCollection<CompanyTrainingProjectOption>(
            projects.Select((project, index) =>
                new CompanyTrainingProjectOption(project.Title, index == 0)));
        foreach (var project in Projects)
        {
            project.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(CompanyTrainingProjectOption.IsSelected))
                    OnPropertyChanged(nameof(CanSubmit));
            };
        }
        NewHireOptions = ["Trần Minh Anh", "Đặng Gia Hân", "Nguyễn Gia Bảo", "Nguyễn Hoàng Yến"];
        foreach (var program in Programs)
            program.SelectedNewHire = NewHireOptions[0];

        SubmitProgramCommand = new RelayCommand(_ => SubmitProgram(), _ => CanSubmit);
        ApproveProgramCommand = new RelayCommand(ApproveProgram);
        RejectProgramCommand = new RelayCommand(RejectProgram);
        AssignProgramCommand = new RelayCommand(AssignProgram);
        OpenProgramDetailsCommand = new RelayCommand(OpenProgramDetails);
        CloseProgramDetailsCommand = new RelayCommand(_ => IsDetailsOpen = false);
    }

    public ObservableCollection<CompanyTrainingProjectOption> Projects { get; }
    public ObservableCollection<string> NewHireOptions { get; }
    public ObservableCollection<CompanyTrainingProgram> Programs { get; }
    public bool CanCreateTraining => _canCreate;
    public bool CanReviewTraining => _canReview;
    public bool CanAssignTraining => _canAssign;
    public string AccessRoleLabel => CanReviewTraining
        ? "QUẢN TRỊ DOANH NGHIỆP"
        : CanCreateTraining
            ? "NGƯỜI ĐÀO TẠO"
            : "NGƯỜI ĐƯỢC GIAO ĐÀO TẠO";
    public GridLength CreateColumnWidth => CanCreateTraining
        ? new GridLength(0.9, GridUnitType.Star)
        : new GridLength(0, GridUnitType.Pixel);
    public ICommand SubmitProgramCommand { get; }
    public ICommand ApproveProgramCommand { get; }
    public ICommand RejectProgramCommand { get; }
    public ICommand AssignProgramCommand { get; }
    public ICommand OpenProgramDetailsCommand { get; }
    public ICommand CloseProgramDetailsCommand { get; }

    public CompanyTrainingProgram? SelectedProgram
    {
        get => _selectedProgram;
        private set => SetProperty(ref _selectedProgram, value);
    }

    public bool IsDetailsOpen
    {
        get => _isDetailsOpen;
        private set => SetProperty(ref _isDetailsOpen, value);
    }

    public string Title
    {
        get => _title;
        set
        {
            if (SetProperty(ref _title, value))
                OnPropertyChanged(nameof(CanSubmit));
        }
    }

    public string Topic
    {
        get => _topic;
        set
        {
            if (SetProperty(ref _topic, value))
                OnPropertyChanged(nameof(CanSubmit));
        }
    }

    public string Requirements
    {
        get => _requirements;
        set
        {
            if (SetProperty(ref _requirements, value))
                OnPropertyChanged(nameof(CanSubmit));
        }
    }

    public string CreatorName { get; }
    public string Notice
    {
        get => _notice;
        private set => SetProperty(ref _notice, value);
    }

    public int PendingCount => Programs.Count(program => program.IsPendingReview);
    public int ApprovedCount => Programs.Count(program => program.SequenceNumber.HasValue);
    public int AssignedNewHireCount => Programs
        .Where(program => program.IsAssigned)
        .Select(program => program.TargetNewHire!)
        .Distinct(StringComparer.Ordinal)
        .Count();

    public bool CanSubmit =>
        !string.IsNullOrWhiteSpace(Title) &&
        !string.IsNullOrWhiteSpace(Topic) &&
        !string.IsNullOrWhiteSpace(Requirements) &&
        CanCreateTraining &&
        Projects.Any(project => project.IsSelected);

    private void SubmitProgram()
    {
        if (!CanSubmit)
        {
            Notice = "Vui lòng nhập đủ thông tin và chọn ít nhất một dự án.";
            return;
        }

        var selectedProjectNames = Projects
            .Where(project => project.IsSelected)
            .Select(project => project.Name)
            .ToArray();
        var program = new CompanyTrainingProgram(
            Guid.NewGuid(),
            Title.Trim(),
            Topic.Trim(),
            Requirements.Trim(),
            CreatorName,
            DateTime.Now.ToString("dd/MM/yyyy"),
            null,
            selectedProjectNames,
            "Chờ duyệt",
            steps: selectedProjectNames
                .Select(projectName => new CompanyTrainingTask(projectName, Requirements.Trim())));
        program.SelectedNewHire = NewHireOptions[0];
        Programs.Insert(0, program);

        Title = string.Empty;
        Topic = string.Empty;
        Requirements = string.Empty;
        Notice = "Đã gửi chương trình đến hàng đợi duyệt.";
        NotifyProgramCountsChanged();
    }

    private void ApproveProgram(object? parameter)
    {
        EnsureCanReview();
        if (parameter is not CompanyTrainingProgram { IsPendingReview: true } program ||
            !Programs.Contains(program))
            throw new ArgumentException("Không tìm thấy chương trình đang chờ duyệt.", nameof(parameter));

        var nextSequence = Programs
            .Where(item => item.SequenceNumber.HasValue)
            .Select(item => item.SequenceNumber!.Value)
            .DefaultIfEmpty(0)
            .Max() + 1;
        program.Approve(nextSequence);
        Notice = $"Đã duyệt chương trình #{nextSequence:00}. Chương trình đang chờ nhân sự được phân công giao cho thành viên mới.";
        NotifyProgramCountsChanged();
    }

    private void RejectProgram(object? parameter)
    {
        EnsureCanReview();
        if (parameter is not CompanyTrainingProgram { IsPendingReview: true } program ||
            !Programs.Contains(program))
            throw new ArgumentException("Không tìm thấy chương trình đang chờ duyệt.", nameof(parameter));

        program.Reject("Cần bổ sung đầu ra cần đạt và thời hạn hoàn thành.");
        Notice = $"Đã từ chối chương trình “{program.Title}”.";
        NotifyProgramCountsChanged();
    }

    private void AssignProgram(object? parameter)
    {
        EnsureCanAssign();
        if (parameter is not CompanyTrainingProgram { IsAwaitingAssignment: true } program ||
            !Programs.Contains(program))
            throw new ArgumentException("Không tìm thấy chương trình đã duyệt đang chờ phân công.", nameof(parameter));

        program.AssignToNewHire(program.SelectedNewHire);
        Notice = $"Đã giao chương trình #{program.SequenceNumber:00} cho {program.TargetNewHire}.";
        NotifyProgramCountsChanged();
    }

    private void OpenProgramDetails(object? parameter)
    {
        if (parameter is not CompanyTrainingProgram program || !Programs.Contains(program))
            throw new ArgumentException("Không tìm thấy chương trình đào tạo.", nameof(parameter));

        SelectedProgram = program;
        IsDetailsOpen = true;
    }

    private void EnsureCanReview()
    {
        if (!_canReview)
            throw new UnauthorizedAccessException("Bạn không có quyền duyệt chương trình đào tạo.");
    }

    private void EnsureCanAssign()
    {
        if (!_canAssign)
            throw new UnauthorizedAccessException("Bạn không có quyền phân công chương trình đào tạo.");
    }

    private void NotifyProgramCountsChanged()
    {
        OnPropertyChanged(nameof(PendingCount));
        OnPropertyChanged(nameof(ApprovedCount));
        OnPropertyChanged(nameof(AssignedNewHireCount));
    }
}

public sealed class CompanyTrainingProjectOption : ViewModelBase
{
    private bool _isSelected;

    public CompanyTrainingProjectOption(string name, bool isSelected)
    {
        Name = name;
        _isSelected = isSelected;
    }

    public string Name { get; }
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
