using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffMyTrainingViewModel : ViewModelBase
{
    private readonly Dictionary<CompanyTrainingTask, (Guid ProgramId, Guid TaskId)> _taskIds = new();
    private bool _restoringTaskState;
    private string _dataNotice = "Đang tải chương trình đào tạo từ API...";

    public StaffMyTrainingViewModel(string staffName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(staffName);
        StaffName = staffName;
        Assignments = [];
        _ = LoadAsync();
    }

    public string StaffName { get; }
    public ObservableCollection<CompanyTrainingProgram> Assignments { get; }
    public int AssignmentCount => Assignments.Count;
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    private async Task LoadAsync()
    {
        try
        {
            var access = await ApiServices.Shared.GetAsync<RecruitmentAccessResponse>("me/recruitment-access");
            if (!access.Succeeded || access.Data?.CompanyId is not { } companyId)
            {
                DataNotice = access.Succeeded
                    ? "API không trả mã công ty cho tài khoản hiện tại."
                    : access.Message;
                return;
            }
            _companyId = companyId;

            var response = await ApiServices.Shared.GetAsync<TrainingPage>(
                $"companies/{companyId:D}/training-programs?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Assignments.Clear();
            _taskIds.Clear();
            foreach (var program in response.Data.Items)
            {
                var tasks = program.Tasks.Select(task =>
                    new CompanyTrainingTask(task.ProjectName, task.Requirement, task.IsCompleted)).ToArray();
                var viewModel = new CompanyTrainingProgram(
                    program.Id,
                    program.Title,
                    program.Topic,
                    program.Requirements,
                    program.CreatedBy,
                    program.SubmittedAtUtc.ToLocalTime().ToString("g"),
                    program.AssignedStaff,
                    program.Tasks.Select(task => task.ProjectName).Distinct().ToArray(),
                    program.Status,
                    program.SequenceNumber,
                    program.ReviewNote ?? "",
                    tasks);
                Assignments.Add(viewModel);
                for (var index = 0; index < tasks.Length; index++)
                {
                    var task = tasks[index];
                    _taskIds[task] = (program.Id, program.Tasks[index].Id);
                    task.PropertyChanged += OnTaskPropertyChanged;
                }
            }
            DataNotice = "Chương trình đào tạo được tải từ API.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải chương trình đào tạo đã hết thời gian chờ.";
        }
    }

    private async void OnTaskPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (_restoringTaskState || args.PropertyName != nameof(CompanyTrainingTask.IsCompleted) ||
            sender is not CompanyTrainingTask task ||
            !_taskIds.TryGetValue(task, out var ids))
            return;

        var target = Assignments.FirstOrDefault(program => program.Id == ids.ProgramId);
        var taskIndex = target?.Steps.IndexOf(task) ?? -1;
        if (target is null || taskIndex < 0)
            return;
        var previousValue = !task.IsCompleted;

        try
        {
            var response = await ApiServices.Shared.PatchAsync<TrainingProgramResponse>(
                $"companies/{_companyId:D}/training-programs/{ids.ProgramId:D}/tasks/{ids.TaskId:D}",
                new { isCompleted = task.IsCompleted });
            if (response.Succeeded)
            {
                DataNotice = response.Message;
                return;
            }
            DataNotice = response.Message;
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu cập nhật đầu việc đào tạo đã hết thời gian chờ.";
        }

        _restoringTaskState = true;
        task.IsCompleted = previousValue;
        _restoringTaskState = false;
    }

    private Guid _companyId;

    public sealed record RecruitmentAccessResponse(Guid? CompanyId, bool CanManageRecruitment);
    public sealed record TrainingPage(
        IReadOnlyList<TrainingProgramResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record TrainingProgramResponse(
        Guid Id, Guid CompanyId, string Title, string Topic, string Requirements, string Status,
        int? SequenceNumber, string CreatedBy, DateTimeOffset SubmittedAtUtc, string? ReviewNote,
        string? ReviewedBy, DateTimeOffset? ReviewedAtUtc, Guid? AssignedStaffId, string? AssignedStaff,
        DateTimeOffset? AssignedAtUtc, int CompletedTaskCount, int ProgressPercent, bool IsComplete,
        IReadOnlyList<TrainingTaskResponse> Tasks);
    public sealed record TrainingTaskResponse(
        Guid Id, Guid ProjectId, string ProjectName, string Requirement, bool IsCompleted,
        DateTimeOffset? CompletedAtUtc);
}
