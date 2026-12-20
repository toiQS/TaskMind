using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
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
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;
    private string _dataNotice = "API không cung cấp lịch sử đánh giá hoặc cập nhật cấp độ kỹ năng.";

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
        if (authorizedProjects.Any(project => !availableProjectIds.Contains(project.Id)))
            throw new UnauthorizedAccessException("Danh sách dự án được đánh giá không hợp lệ.");

        _responsiblePerson = responsiblePerson;
        Projects = new ObservableCollection<CompanyProject>(authorizedProjects);
        _authorizedProjectIds = authorizedProjects.Select(project => project.Id)
            .ToHashSet();
        Reviews = [];
        _selectedReview = Reviews.FirstOrDefault();
        Reviews.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasReviews));
            OnPropertyChanged(nameof(HasNoReviews));
            if (SelectedReview is null)
                SelectedReview = Reviews.FirstOrDefault();
        };

        SkillNames = [];
        SkillLevels = ["1", "2", "3", "4", "5"];
        _selectedProject = Projects.FirstOrDefault();
        RefreshStaffOptions();
        _selectedSkill = SkillNames.FirstOrDefault();
        OpenCreateDialogCommand = new RelayCommand(_ => OpenCreateDialog());
        CloseDialogCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
        SaveReviewCommand = new RelayCommand(_ => SaveReview());
        _ = LoadApiDataAsync();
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
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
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

        DialogMessage = "API chỉ hỗ trợ tạo yêu cầu phản ánh kỹ năng; chưa có endpoint đọc hoặc ghi nhận cấp độ đánh giá.";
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

    private async Task LoadApiDataAsync()
    {
        try
        {
            var skills = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<SkillResponse>>(
                "skills?page=1&pageSize=100");
            SkillNames.Clear();
            foreach (var skill in skills.Items)
                SkillNames.Add(skill.Name);
            SelectedSkill = SkillNames.FirstOrDefault();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
            return;
        }

        if (_companyId is not { } companyId)
        {
            DataNotice = "Không tìm thấy mã công ty. " + DataNotice;
            return;
        }

        try
        {
            var requests = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<ReflectionRequestResponse>>(
                $"companies/{companyId:D}/skill-reflection-requests");
            DataNotice = $"DỮ LIỆU TỪ API · Có {requests.Items.Count} yêu cầu phản ánh; API không trả kết quả cấp độ đánh giá.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
        }
    }

    private sealed record SkillResponse(Guid Id, string Name, string Status, string Category);
    private sealed record ReflectionRequestResponse(
        Guid Id, Guid StaffId, string StaffName, Guid SkillId, string SkillName, string Status, string? DecisionNote);
}
