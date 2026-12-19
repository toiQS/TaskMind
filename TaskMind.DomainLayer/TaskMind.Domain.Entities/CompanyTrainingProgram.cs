using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(CompanyId), nameof(WorkflowStatus))]
[Index(nameof(CompanyId), nameof(SequenceNumber), IsUnique = true)]
public sealed class CompanyTrainingProgram : AggregateRoot
{
    public Guid CompanyId { get; private set; }
    public Company Company { get; private set; } = null!;
    public Guid CreatedByStaffId { get; private set; }
    public Staff CreatedByStaff { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public string Topic { get; private set; } = string.Empty;
    public string Requirements { get; private set; } = string.Empty;
    public CompanyTrainingProgramStatus WorkflowStatus { get; private set; } =
        CompanyTrainingProgramStatus.PendingReview;
    public int? SequenceNumber { get; private set; }
    public Guid? ReviewedByAdminId { get; private set; }
    public AdminCompany? ReviewedByAdmin { get; private set; }
    public string? ReviewNote { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public Guid? AssignedStaffId { get; private set; }
    public Staff? AssignedStaff { get; private set; }
    public DateTimeOffset? AssignedAtUtc { get; private set; }

    private readonly List<CompanyTrainingTask> _tasks = [];
    public IReadOnlyCollection<CompanyTrainingTask> Tasks => _tasks.AsReadOnly();

    public bool IsComplete => _tasks.Count > 0 && _tasks.All(task => task.IsCompleted);
    public int CompletedTaskCount => _tasks.Count(task => task.IsCompleted);
    public int ProgressPercent => _tasks.Count == 0 ? 0 : CompletedTaskCount * 100 / _tasks.Count;

    private CompanyTrainingProgram() { }

    private CompanyTrainingProgram(
        Company company,
        Staff creator,
        string title,
        string topic,
        string requirements,
        DateTimeOffset submittedAtUtc)
    {
        CompanyId = company.Id;
        Company = company;
        CreatedByStaffId = creator.Id;
        CreatedByStaff = creator;
        Title = title.Trim();
        Topic = topic.Trim();
        Requirements = requirements.Trim();
        SubmittedAtUtc = submittedAtUtc.ToUniversalTime();
    }

    public static Result<CompanyTrainingProgram> Submit(
        Company company,
        Staff creator,
        string title,
        string topic,
        string requirements,
        IEnumerable<CompanyTrainingTaskInput> tasks,
        DateTimeOffset? submittedAtUtc = null)
    {
        if (company is null || company.Id == Guid.Empty || !company.IsVerified ||
            company.Status != EntityStatus.Active)
            return Result<CompanyTrainingProgram>.Failure("Công ty phải được xác minh và đang hoạt động.");
        if (creator is null ||
            creator.Id == Guid.Empty ||
            !creator.IsActive ||
            creator.Status != EntityStatus.Active ||
            !creator.IsVerified ||
            creator.CompanyId != company.Id ||
            creator.DepartmentRole != StaffDepartmentRole.Trainer)
            return Result<CompanyTrainingProgram>.Failure("Người tạo phải là nhân sự đào tạo đang hoạt động của công ty.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(topic) || topic.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(requirements) || requirements.Trim().Length > 4000)
            return Result<CompanyTrainingProgram>.Failure("Tên, chủ đề và yêu cầu chương trình là bắt buộc và phải trong giới hạn.");

        var taskInputs = tasks?.ToArray();
        if (taskInputs is null || taskInputs.Length is 0 or > 500 ||
            taskInputs.Any(input =>
                input is null ||
                input.Project is null ||
                input.Project.Id == Guid.Empty ||
                input.Project.SourceType != ProjectSourceType.Company ||
                input.Project.OwningEntityId != company.Id ||
                input.Project.Status != EntityStatus.Active ||
                input.Project.ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled ||
                string.IsNullOrWhiteSpace(input.Requirement) ||
                input.Requirement.Trim().Length > 1000))
            return Result<CompanyTrainingProgram>.Failure("Các đầu việc phải hợp lệ và liên kết dự án đang hoạt động của cùng công ty.");

        var program = new CompanyTrainingProgram(
            company, creator, title, topic, requirements, submittedAtUtc ?? DateTimeOffset.UtcNow);
        program._tasks.AddRange(taskInputs.Select(input =>
            CompanyTrainingTask.Create(program.Id, input.Project, input.Requirement)));
        return Result<CompanyTrainingProgram>.Success(program);
    }

    public Result Approve(AdminCompany reviewer, int sequenceNumber, DateTimeOffset reviewedAtUtc)
    {
        if (!CanReview(reviewer))
            return Result.Failure("Người duyệt phải là quản trị viên của cùng công ty.");
        if (WorkflowStatus != CompanyTrainingProgramStatus.PendingReview)
            return Result.Failure("Chỉ chương trình đang chờ duyệt mới có thể được duyệt.");
        if (sequenceNumber <= 0)
            return Result.Failure("Số thứ tự chương trình phải lớn hơn 0.");
        if (reviewedAtUtc.ToUniversalTime() < SubmittedAtUtc)
            return Result.Failure("Thời điểm duyệt không thể trước lúc gửi chương trình.");

        SequenceNumber = sequenceNumber;
        ReviewedByAdminId = reviewer.Id;
        ReviewedByAdmin = reviewer;
        ReviewNote = null;
        ReviewedAtUtc = reviewedAtUtc.ToUniversalTime();
        WorkflowStatus = CompanyTrainingProgramStatus.Approved;
        return Result.Success();
    }

    public Result Reject(AdminCompany reviewer, string reason, DateTimeOffset reviewedAtUtc)
    {
        if (!CanReview(reviewer))
            return Result.Failure("Người duyệt phải là quản trị viên của cùng công ty.");
        if (WorkflowStatus != CompanyTrainingProgramStatus.PendingReview)
            return Result.Failure("Chỉ chương trình đang chờ duyệt mới có thể bị từ chối.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            return Result.Failure("Lý do từ chối bắt buộc và tối đa 500 ký tự.");
        if (reviewedAtUtc.ToUniversalTime() < SubmittedAtUtc)
            return Result.Failure("Thời điểm xử lý không thể trước lúc gửi chương trình.");

        ReviewedByAdminId = reviewer.Id;
        ReviewedByAdmin = reviewer;
        ReviewNote = reason.Trim();
        ReviewedAtUtc = reviewedAtUtc.ToUniversalTime();
        WorkflowStatus = CompanyTrainingProgramStatus.Rejected;
        return Result.Success();
    }

    public Result AssignToNewHire(Staff newHire, Staff assigningTrainer, DateTimeOffset assignedAtUtc)
    {
        if (WorkflowStatus != CompanyTrainingProgramStatus.Approved)
            return Result.Failure("Chỉ chương trình đã duyệt và chưa được phân công mới có thể giao.");
        if (!IsActiveTrainer(assigningTrainer))
            return Result.Failure("Người phân công phải là nhân sự đào tạo đang hoạt động của công ty.");
        if (newHire is null ||
            !newHire.IsActive ||
            newHire.Status != EntityStatus.Active ||
            !newHire.IsVerified ||
            newHire.CompanyId != CompanyId)
            return Result.Failure("Nhân sự được giao phải đang hoạt động trong cùng công ty.");
        if (ReviewedAtUtc is not DateTimeOffset reviewedAtUtc ||
            assignedAtUtc.ToUniversalTime() < reviewedAtUtc)
            return Result.Failure("Thời điểm phân công không thể trước lúc duyệt chương trình.");

        AssignedStaffId = newHire.Id;
        AssignedStaff = newHire;
        AssignedAtUtc = assignedAtUtc.ToUniversalTime();
        WorkflowStatus = CompanyTrainingProgramStatus.Assigned;
        return Result.Success();
    }

    public Result SetTaskCompletion(
        Guid taskId,
        Guid staffId,
        bool isCompleted,
        DateTimeOffset changedAtUtc)
    {
        if (WorkflowStatus != CompanyTrainingProgramStatus.Assigned || AssignedStaffId != staffId)
            return Result.Failure("Chỉ nhân sự được giao mới có thể cập nhật tiến độ chương trình.");
        var task = _tasks.SingleOrDefault(item => item.Id == taskId);
        if (task is null)
            return Result.Failure("Không tìm thấy đầu việc trong chương trình.");
        if (AssignedAtUtc is not DateTimeOffset assignedAtUtc ||
            changedAtUtc.ToUniversalTime() < assignedAtUtc)
            return Result.Failure("Thời điểm cập nhật không thể trước lúc phân công chương trình.");
        return task.SetCompletion(isCompleted, changedAtUtc);
    }

    private bool CanReview(AdminCompany? reviewer) =>
        reviewer is not null &&
        reviewer.Id != Guid.Empty &&
        reviewer.CompanyId == CompanyId &&
        reviewer.Status == EntityStatus.Active &&
        reviewer.IsVerified;

    private bool IsActiveTrainer(Staff? staff) =>
        staff is not null &&
        staff.Id != Guid.Empty &&
        staff.IsActive &&
        staff.Status == EntityStatus.Active &&
        staff.IsVerified &&
        staff.CompanyId == CompanyId &&
        staff.DepartmentRole == StaffDepartmentRole.Trainer;
}

public sealed record CompanyTrainingTaskInput(Project Project, string Requirement);

public sealed class CompanyTrainingTask
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CompanyTrainingProgramId { get; private set; }
    public CompanyTrainingProgram Program { get; private set; } = null!;
    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;
    public string Requirement { get; private set; } = string.Empty;
    public bool IsCompleted { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    private CompanyTrainingTask() { }

    private CompanyTrainingTask(Guid programId, Project project, string requirement)
    {
        CompanyTrainingProgramId = programId;
        ProjectId = project.Id;
        Project = project;
        Requirement = requirement.Trim();
    }

    internal static CompanyTrainingTask Create(Guid programId, Project project, string requirement) =>
        new(programId, project, requirement);

    internal Result SetCompletion(bool isCompleted, DateTimeOffset changedAtUtc)
    {
        if (isCompleted && !IsCompleted)
            CompletedAtUtc = changedAtUtc.ToUniversalTime();
        else if (!isCompleted)
            CompletedAtUtc = null;

        IsCompleted = isCompleted;
        return Result.Success();
    }
}
