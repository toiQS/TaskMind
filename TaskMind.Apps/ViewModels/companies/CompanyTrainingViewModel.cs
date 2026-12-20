using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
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
    private string _notice = "Đang tải dữ liệu từ API...";
    private CompanyTrainingProgram? _selectedProgram;
    private bool _isDetailsOpen;
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;
    private readonly Dictionary<string, Guid> _projectIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Guid> _staffIds = new(StringComparer.Ordinal);
    private readonly Dictionary<CompanyTrainingTask, Guid> _taskIds = [];
    private readonly Dictionary<CompanyTrainingTask, bool> _taskStates = [];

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
        Programs = [];

        Projects = [];
        NewHireOptions = [];

        SubmitProgramCommand = new AsyncRelayCommand(SubmitProgramAsync, () => CanSubmit);
        ApproveProgramCommand = new RelayCommand(ApproveProgram);
        RejectProgramCommand = new RelayCommand(RejectProgram);
        AssignProgramCommand = new RelayCommand(AssignProgram);
        OpenProgramDetailsCommand = new RelayCommand(OpenProgramDetails);
        CloseProgramDetailsCommand = new RelayCommand(_ => IsDetailsOpen = false);
        _ = LoadAsync();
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

    private async Task LoadAsync()
    {
        if (_companyId is not { } companyId)
        {
            Notice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var projects = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<ProjectResponse>>(
                "projects?role=Company&page=1&pageSize=100");
            _projectIds.Clear();
            Projects.Clear();
            foreach (var item in projects.Items)
            {
                var project = ToProject(item);
                _projectIds[project.Title] = project.Id;
                AddProjectOption(new CompanyTrainingProjectOption(project.Title, Projects.Count == 0));
            }
            OnPropertyChanged(nameof(CanSubmit));

            var staff = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<StaffResponse>>(
                $"companies/{companyId:D}/staff?page=1&pageSize=100");
            _staffIds.Clear();
            NewHireOptions.Clear();
            foreach (var member in staff.Items.Where(item => item.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)))
            {
                _staffIds[member.DisplayName] = member.UserId;
                NewHireOptions.Add(member.DisplayName);
            }

            var programs = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<TrainingProgramResponse>>(
                $"companies/{companyId:D}/training-programs?page=1&pageSize=100");
            Programs.Clear();
            foreach (var item in programs.Items)
                AddProgram(ToProgram(item));
            Notice = "DỮ LIỆU TỪ API";
            NotifyProgramCountsChanged();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            Projects.Clear();
            Programs.Clear();
            NewHireOptions.Clear();
            OnPropertyChanged(nameof(CanSubmit));
            NotifyProgramCountsChanged();
            Notice = exception.Message;
        }
    }

    private async Task SubmitProgramAsync()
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
        if (_companyId is not { } companyId ||
            selectedProjectNames.Any(name => !_projectIds.ContainsKey(name)))
        {
            Notice = "Không tìm thấy mã công ty hoặc mã dự án trong phiên đăng nhập.";
            return;
        }
        try
        {
            var response = await CompanyApiContext.PostRequiredAsync<TrainingProgramResponse>(
                $"companies/{companyId:D}/training-programs",
                new
                {
                    Title = Title.Trim(),
                    Topic = Topic.Trim(),
                    Requirements = Requirements.Trim(),
                    Tasks = selectedProjectNames.Select(name => new
                    {
                        ProjectId = _projectIds[name],
                        Requirement = Requirements.Trim()
                    }).ToArray()
                });
            AddProgram(ToProgram(response));
            Title = string.Empty;
            Topic = string.Empty;
            Requirements = string.Empty;
            Notice = "Đã gửi chương trình đến hàng đợi duyệt.";
            NotifyProgramCountsChanged();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            Notice = exception.Message;
        }
    }

    private void ApproveProgram(object? parameter) => _ = ApproveProgramAsync(parameter);

    private async Task ApproveProgramAsync(object? parameter)
    {
        EnsureCanReview();
        if (parameter is not CompanyTrainingProgram { IsPendingReview: true } program ||
            !Programs.Contains(program))
            throw new ArgumentException("Không tìm thấy chương trình đang chờ duyệt.", nameof(parameter));

        if (_companyId is not { } companyId)
            return;
        try
        {
            var response = await CompanyApiContext.PostRequiredAsync<TrainingProgramResponse>(
                $"companies/{companyId:D}/training-programs/{program.Id:D}/approve");
            ReplaceProgram(program, ToProgram(response));
            Notice = $"Đã duyệt chương trình #{response.SequenceNumber:00}.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            Notice = exception.Message;
        }
        NotifyProgramCountsChanged();
    }

    private void RejectProgram(object? parameter) => _ = RejectProgramAsync(parameter);

    private async Task RejectProgramAsync(object? parameter)
    {
        EnsureCanReview();
        if (parameter is not CompanyTrainingProgram { IsPendingReview: true } program ||
            !Programs.Contains(program))
            throw new ArgumentException("Không tìm thấy chương trình đang chờ duyệt.", nameof(parameter));

        if (_companyId is not { } companyId)
            return;
        try
        {
            var response = await CompanyApiContext.PostRequiredAsync<TrainingProgramResponse>(
                $"companies/{companyId:D}/training-programs/{program.Id:D}/reject",
                new { Reason = "Cần bổ sung đầu ra cần đạt và thời hạn hoàn thành." });
            ReplaceProgram(program, ToProgram(response));
            Notice = $"Đã từ chối chương trình “{program.Title}”.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            Notice = exception.Message;
        }
        NotifyProgramCountsChanged();
    }

    private void AssignProgram(object? parameter) => _ = AssignProgramAsync(parameter);

    private async Task AssignProgramAsync(object? parameter)
    {
        EnsureCanAssign();
        if (parameter is not CompanyTrainingProgram { IsAwaitingAssignment: true } program ||
            !Programs.Contains(program))
            throw new ArgumentException("Không tìm thấy chương trình đã duyệt đang chờ phân công.", nameof(parameter));

        if (_companyId is not { } companyId || !_staffIds.TryGetValue(program.SelectedNewHire, out var staffId))
        {
            Notice = "Không tìm thấy mã công ty hoặc nhân viên được chọn.";
            return;
        }
        try
        {
            var response = await CompanyApiContext.PostRequiredAsync<TrainingProgramResponse>(
                $"companies/{companyId:D}/training-programs/{program.Id:D}/assignment",
                new { StaffId = staffId });
            ReplaceProgram(program, ToProgram(response));
            Notice = $"Đã giao chương trình #{program.SequenceNumber:00} cho {program.SelectedNewHire}.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            Notice = exception.Message;
        }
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

    private void AddProgram(CompanyTrainingProgram program)
    {
        program.SelectedNewHire = NewHireOptions.FirstOrDefault() ?? string.Empty;
        Programs.Add(program);
        foreach (var task in program.Steps)
        {
            _taskStates[task] = task.IsCompleted;
            task.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(CompanyTrainingTask.IsCompleted) &&
                    _taskIds.TryGetValue(task, out var taskId) &&
                    _taskStates.TryGetValue(task, out var priorState) &&
                    priorState != task.IsCompleted)
                {
                    var completed = task.IsCompleted;
                    _taskStates[task] = completed;
                    _ = SaveTaskStateAsync(program.Id, taskId, task, completed, priorState);
                }
            };
        }
    }

    private void AddProjectOption(CompanyTrainingProjectOption option)
        {
            option.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(CompanyTrainingProjectOption.IsSelected))
                    OnPropertyChanged(nameof(CanSubmit));
            };
            Projects.Add(option);
        }

    private void ReplaceProgram(CompanyTrainingProgram oldProgram, CompanyTrainingProgram newProgram)
    {
        var index = Programs.IndexOf(oldProgram);
        if (index < 0)
            return;
        Programs.RemoveAt(index);
        AddProgram(newProgram);
        var newIndex = Programs.IndexOf(newProgram);
        if (newIndex != index)
        {
            Programs.RemoveAt(newIndex);
            Programs.Insert(index, newProgram);
        }
    }

    private async Task SaveTaskStateAsync(
        Guid programId, Guid taskId, CompanyTrainingTask task, bool isCompleted, bool previousState)
    {
        if (_companyId is not { } companyId)
            return;
        try
        {
            await CompanyApiContext.PatchRequiredAsync<TrainingProgramResponse>(
                $"companies/{companyId:D}/training-programs/{programId:D}/tasks/{taskId:D}",
                new { IsCompleted = isCompleted });
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            _taskStates[task] = previousState;
            task.IsCompleted = previousState;
            Notice = exception.Message;
        }
    }

    private CompanyTrainingProgram ToProgram(TrainingProgramResponse item)
    {
        var steps = item.Tasks.Select(task =>
        {
            var model = new CompanyTrainingTask(task.ProjectName, task.Requirement, task.IsCompleted);
            _taskIds[model] = task.Id;
            return model;
        }).ToArray();
        var status = item.SequenceNumber.HasValue
            ? item.AssignedStaff is null ? "Đã duyệt · Chưa giao" : "Đã duyệt · Đã giao"
            : item.Status.Contains("Reject", StringComparison.OrdinalIgnoreCase) ? "Không duyệt" : "Chờ duyệt";
        return new(item.Id, item.Title, item.Topic, item.Requirements, item.CreatedBy,
            item.SubmittedAtUtc.ToLocalTime().ToString("dd/MM/yyyy"), item.AssignedStaff,
            item.Tasks.Select(task => task.ProjectName).Distinct().ToArray(),
            status, item.SequenceNumber, item.ReviewNote ?? string.Empty, steps);
    }

    private static CompanyProject ToProject(ProjectResponse item) =>
        new(item.Id, item.Name, item.Description, string.Empty, ParseProjectStatus(item.Status),
            item.UpdatedAt.ToLocalTime().ToString("dd/MM/yyyy"), string.Empty, []);

    private static CompanyProjectStatus ParseProjectStatus(string status) =>
        status.ToLowerInvariant() switch
        {
            "paused" => CompanyProjectStatus.Paused,
            "completed" => CompanyProjectStatus.Completed,
            "cancelled" or "canceled" => CompanyProjectStatus.Cancelled,
            _ => CompanyProjectStatus.InProgress
        };

    private sealed record ProjectResponse(
        Guid Id, string Name, string Description, string Status, string OwnerName, DateTimeOffset UpdatedAt);
    private sealed record StaffResponse(
        Guid UserId, string DisplayName, string Email, string MemberType, string Status, string? DepartmentRole);
    private sealed record TrainingProgramResponse(
        Guid Id, Guid CompanyId, string Title, string Topic, string Requirements, string Status,
        int? SequenceNumber, string CreatedBy, DateTimeOffset SubmittedAtUtc, string? ReviewNote,
        string? ReviewedBy, DateTimeOffset? ReviewedAtUtc, Guid? AssignedStaffId, string? AssignedStaff,
        DateTimeOffset? AssignedAtUtc, int CompletedTaskCount, int ProgressPercent, bool IsComplete,
        IReadOnlyList<TrainingTaskResponse> Tasks);
    private sealed record TrainingTaskResponse(
        Guid Id, Guid ProjectId, string ProjectName, string Requirement, bool IsCompleted, DateTimeOffset? CompletedAtUtc);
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
