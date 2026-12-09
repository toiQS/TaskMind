using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanySkillAssessmentsViewModel : ViewModelBase
{
    private readonly HashSet<Guid> _authorizedProjectIds;
    private readonly string _responsiblePerson;
    private CompanyProject? _selectedProject;
    private string? _selectedStaffName;
    private string? _selectedSkill;
    private string _previousLevel = "2";
    private string _newLevel = "3";
    private string _reason = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isCreateDialogOpen;
    private CompanySkillAssessment? _selectedReview;

    public CompanySkillAssessmentsViewModel(
        ObservableCollection<CompanyProject> projects,
        string responsiblePerson,
        IReadOnlyCollection<CompanyProject> authorizedProjects)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentException.ThrowIfNullOrWhiteSpace(responsiblePerson);
        ArgumentNullException.ThrowIfNull(authorizedProjects);
        var availableProjectIds = projects.Select(project => project.Id)
            .ToHashSet();
        if (authorizedProjects.Count == 0)
            throw new UnauthorizedAccessException("Bạn chưa được phân công đứng đầu dự án nào.");
        if (authorizedProjects.Any(project => !availableProjectIds.Contains(project.Id)))
            throw new UnauthorizedAccessException("Danh sách dự án được đánh giá không hợp lệ.");

        _responsiblePerson = responsiblePerson;
        Projects = new ObservableCollection<CompanyProject>(authorizedProjects);
        _authorizedProjectIds = authorizedProjects.Select(project => project.Id)
            .ToHashSet();
        Reviews = new ObservableCollection<CompanySkillAssessment>(
        new CompanySkillAssessment[]
        {
            new(Guid.NewGuid(), CompanyProjectsViewModel.PreviewProjectOneId, "Nền tảng học tập số", "Lê Minh Khang",
                "Phát triển phần mềm", 2, 3,
                "Chủ động xử lý lỗi và hoàn thành các đầu việc kỹ thuật đúng hạn.",
                "Nguyễn Hoàng Yến", "02/12/2026"),
            new(Guid.NewGuid(), CompanyProjectsViewModel.PreviewProjectTwoId, "GreenTech", "Đặng Gia Hân",
                "Giao tiếp", 3, 2,
                "Cần cải thiện việc cập nhật tiến độ và phản hồi các bên liên quan.",
                "Trần Minh Phúc", "01/12/2026"),
            new(Guid.NewGuid(), CompanyProjectsViewModel.PreviewProjectOneId, "Nền tảng học tập số", "Võ Ngọc Mai",
                "Thiết kế sản phẩm", 2, 3,
                "Thiết kế mới đáp ứng tốt yêu cầu truy cập và trải nghiệm người dùng.",
                "Nguyễn Hoàng Yến", "29/11/2026")
        }.Where(review => _authorizedProjectIds.Contains(review.ProjectId)));
        _selectedReview = Reviews.FirstOrDefault();
        Reviews.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasReviews));
            OnPropertyChanged(nameof(HasNoReviews));
            if (SelectedReview is null)
                SelectedReview = Reviews.FirstOrDefault();
        };

        SkillNames =
        [
            "Giao tiếp",
            "Phát triển phần mềm",
            "Quản lý dự án",
            "Thiết kế sản phẩm",
            "Kiểm thử"
        ];
        SkillLevels = ["1", "2", "3", "4", "5"];
        _selectedProject = Projects[0];
        RefreshStaffOptions();
        _selectedSkill = SkillNames[0];
        OpenCreateDialogCommand = new RelayCommand(_ => OpenCreateDialog());
        CloseDialogCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
        SaveReviewCommand = new RelayCommand(_ => SaveReview());
    }

    public ObservableCollection<CompanyProject> Projects { get; }
    public ObservableCollection<string> StaffOptions { get; } = [];
    public ObservableCollection<string> SkillNames { get; }
    public ObservableCollection<string> SkillLevels { get; }
    public ObservableCollection<CompanySkillAssessment> Reviews { get; }
    public CompanySkillAssessment? SelectedReview
    {
        get => _selectedReview;
        set
        {
            if (SetProperty(ref _selectedReview, value))
                OnPropertyChanged(nameof(RecordedAtLabel));
        }
    }
    public bool HasReviews => Reviews.Count > 0;
    public bool HasNoReviews => !HasReviews;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool IsAnyDialogOpen => IsCreateDialogOpen;
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public string ResponsiblePerson => _responsiblePerson;
    public string RecordedAtLabel => SelectedReview is null
        ? string.Empty
        : $"Ngày ghi nhận: {SelectedReview.RecordedAt}";

    public CompanyProject? SelectedProject
    {
        get => _selectedProject;
        set
        {
            if (!SetProperty(ref _selectedProject, value))
                return;
            RefreshStaffOptions();
        }
    }

    public string? SelectedStaffName
    {
        get => _selectedStaffName;
        set => SetProperty(ref _selectedStaffName, value);
    }

    public string? SelectedSkill
    {
        get => _selectedSkill;
        set => SetProperty(ref _selectedSkill, value);
    }

    public string PreviousLevel
    {
        get => _previousLevel;
        set
        {
            if (SetProperty(ref _previousLevel, value) &&
                string.Equals(NewLevel, value, StringComparison.Ordinal))
                NewLevel = SkillLevels.FirstOrDefault(level => level != value) ?? value;
        }
    }

    public string NewLevel
    {
        get => _newLevel;
        set => SetProperty(ref _newLevel, value);
    }

    public string Reason
    {
        get => _reason;
        set => SetProperty(ref _reason, value);
    }

    public string DialogMessage
    {
        get => _dialogMessage;
        private set => SetProperty(ref _dialogMessage, value);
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

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set
        {
            if (SetProperty(ref _isCreateDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public RelayCommand OpenCreateDialogCommand { get; }
    public RelayCommand CloseDialogCommand { get; }
    public RelayCommand SaveReviewCommand { get; }

    private void OpenCreateDialog()
    {
        SelectedProject = Projects.FirstOrDefault();
        SelectedSkill = SkillNames.FirstOrDefault();
        PreviousLevel = "2";
        NewLevel = "3";
        Reason = string.Empty;
        DialogMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private void SaveReview()
    {
        if (SelectedProject is not { } project || !_authorizedProjectIds.Contains(project.Id))
            throw new UnauthorizedAccessException("Bạn không có quyền ghi nhận đánh giá cho dự án này.");
        if (string.IsNullOrWhiteSpace(SelectedStaffName) ||
            !StaffOptions.Contains(SelectedStaffName) ||
            string.IsNullOrWhiteSpace(SelectedSkill) ||
            !SkillNames.Contains(SelectedSkill))
        {
            DialogMessage = "Vui lòng chọn nhân sự và kỹ năng hợp lệ.";
            return;
        }
        if (!int.TryParse(PreviousLevel, out var previousLevel) ||
            !int.TryParse(NewLevel, out var newLevel) ||
            previousLevel is < 1 or > 5 ||
            newLevel is < 1 or > 5 ||
            previousLevel == newLevel)
        {
            DialogMessage = "Cấp kỹ năng mới phải hợp lệ và khác cấp hiện tại.";
            return;
        }
        if (string.IsNullOrWhiteSpace(Reason))
        {
            DialogMessage = "Vui lòng nhập lý do nâng hoặc hạ cấp kỹ năng.";
            return;
        }

        var review = new CompanySkillAssessment(
            Guid.NewGuid(),
            project.Id,
            project.Title,
            SelectedStaffName,
            SelectedSkill,
            previousLevel,
            newLevel,
            Reason.Trim(),
            _responsiblePerson,
            DateTime.Now.ToString("dd/MM/yyyy"));
        Reviews.Insert(0, review);
        SelectedReview = review;
        StatusMessage = $"Đã ghi nhận {review.ChangeLabel.ToLowerInvariant()} kỹ năng “{review.Skill}” của {review.StaffName} trong bản xem trước.";
        IsCreateDialogOpen = false;
    }

    private void RefreshStaffOptions()
    {
        StaffOptions.Clear();
        if (SelectedProject is not { } project || !_authorizedProjectIds.Contains(project.Id))
        {
            SelectedStaffName = null;
            return;
        }

        foreach (var member in project.Members.Where(member =>
                     !string.Equals(member.Name, _responsiblePerson, StringComparison.OrdinalIgnoreCase)))
            if (!StaffOptions.Contains(member.Name, StringComparer.OrdinalIgnoreCase))
                StaffOptions.Add(member.Name);

        SelectedStaffName = StaffOptions.FirstOrDefault();
    }
}
