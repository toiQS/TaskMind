using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

public sealed class CompanyTrainingProgram : EntityBase
{
    private readonly List<CompanyTrainingProgramTask> _tasks = new();

    public Guid CompanyId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Topic { get; private set; } = string.Empty;
    public string Requirements { get; private set; } = string.Empty;
    public CompanyTrainingProgramStatus Progress { get; private set; }
    public int? SequenceNumber { get; private set; }
    public string? ReviewNote { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public Guid? AssignedStaffId { get; private set; }
    public DateTimeOffset? AssignedAtUtc { get; private set; }
    public IReadOnlyCollection<CompanyTrainingProgramTask> Tasks => _tasks.AsReadOnly();

    private CompanyTrainingProgram() { }

    public static ServiceResult<CompanyTrainingProgram> Submit(
        Guid companyId,
        Guid createdByUserId,
        string title,
        string topic,
        string requirements,
        IReadOnlyCollection<(Guid ProjectId, string Requirement)> tasks)
    {
        if (companyId == Guid.Empty || createdByUserId == Guid.Empty)
            return ServiceResult<CompanyTrainingProgram>.Failure("Công ty hoặc người tạo không hợp lệ.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
            return ServiceResult<CompanyTrainingProgram>.Failure("Tiêu đề bắt buộc và tối đa 200 ký tự.");
        if (string.IsNullOrWhiteSpace(topic) || topic.Trim().Length > 200)
            return ServiceResult<CompanyTrainingProgram>.Failure("Chủ đề bắt buộc và tối đa 200 ký tự.");
        if (string.IsNullOrWhiteSpace(requirements) || requirements.Trim().Length > 4000)
            return ServiceResult<CompanyTrainingProgram>.Failure("Yêu cầu bắt buộc và tối đa 4000 ký tự.");
        if (tasks is null || tasks.Count is < 1 or > 500 ||
            tasks.Any(task => task.ProjectId == Guid.Empty ||
                string.IsNullOrWhiteSpace(task.Requirement) || task.Requirement.Trim().Length > 1000))
            return ServiceResult<CompanyTrainingProgram>.Failure("Danh sách nhiệm vụ không hợp lệ.");

        var program = new CompanyTrainingProgram
        {
            CompanyId = companyId,
            CreatedByUserId = createdByUserId,
            Title = title.Trim(),
            Topic = topic.Trim(),
            Requirements = requirements.Trim(),
            Progress = CompanyTrainingProgramStatus.PendingApproval
        };
        foreach (var task in tasks)
            program._tasks.Add(CompanyTrainingProgramTask.Create(program.Id, task.ProjectId, task.Requirement.Trim()));
        return ServiceResult<CompanyTrainingProgram>.Success(program);
    }

    internal ServiceResult Approve(Guid reviewerUserId, int sequenceNumber)
    {
        if (Progress != CompanyTrainingProgramStatus.PendingApproval)
            return ServiceResult.Conflict("Chỉ duyệt được chương trình đang chờ.");
        if (reviewerUserId == Guid.Empty || sequenceNumber < 1)
            return ServiceResult.Failure("Thông tin người duyệt hoặc số thứ tự không hợp lệ.");
        Progress = CompanyTrainingProgramStatus.Approved;
        SequenceNumber = sequenceNumber;
        ReviewedByUserId = reviewerUserId;
        ReviewedAtUtc = DateTimeOffset.UtcNow;
        ReviewNote = null;
        MarkUpdated();
        return ServiceResult.Success("Đã duyệt chương trình đào tạo.");
    }

    internal ServiceResult Reject(Guid reviewerUserId, string reason)
    {
        if (Progress != CompanyTrainingProgramStatus.PendingApproval)
            return ServiceResult.Conflict("Chỉ từ chối được chương trình đang chờ.");
        if (reviewerUserId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            return ServiceResult.Failure("Lý do từ chối bắt buộc và tối đa 500 ký tự.");
        Progress = CompanyTrainingProgramStatus.Rejected;
        ReviewedByUserId = reviewerUserId;
        ReviewedAtUtc = DateTimeOffset.UtcNow;
        ReviewNote = reason.Trim();
        MarkUpdated();
        return ServiceResult.Success("Đã từ chối chương trình đào tạo.");
    }

    public ServiceResult Assign(Guid staffUserId)
    {
        if (Progress != CompanyTrainingProgramStatus.Approved)
            return ServiceResult.Conflict("Chỉ giao được chương trình đã duyệt.");
        if (staffUserId == Guid.Empty)
            return ServiceResult.Failure("Nhân viên được giao không hợp lệ.");
        AssignedStaffId = staffUserId;
        AssignedAtUtc = DateTimeOffset.UtcNow;
        Progress = CompanyTrainingProgramStatus.Assigned;
        MarkUpdated();
        return ServiceResult.Success("Đã giao chương trình đào tạo.");
    }

    public ServiceResult UpdateTask(Guid staffUserId, Guid taskId, bool isCompleted)
    {
        if (AssignedStaffId != staffUserId ||
            Progress is not (CompanyTrainingProgramStatus.Assigned or CompanyTrainingProgramStatus.InProgress))
            return ServiceResult.Forbidden("Chỉ nhân viên được giao mới cập nhật được nhiệm vụ.");
        var task = _tasks.SingleOrDefault(item => item.Id == taskId);
        if (task is null) return ServiceResult.NotFound("Không tìm thấy nhiệm vụ.");
        if (task.IsCompleted == isCompleted)
            return ServiceResult.Conflict("Trạng thái nhiệm vụ không thay đổi.");

        task.SetCompleted(isCompleted);
        Progress = _tasks.All(item => item.IsCompleted)
            ? CompanyTrainingProgramStatus.Completed
            : CompanyTrainingProgramStatus.InProgress;
        MarkUpdated();
        return ServiceResult.Success("Đã cập nhật tiến độ nhiệm vụ.");
    }
}

public sealed class CompanyTrainingProgramTask : EntityBase
{
    public Guid ProgramId { get; private set; }
    public Guid ProjectId { get; private set; }
    public string Requirement { get; private set; } = string.Empty;
    public bool IsCompleted { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    private CompanyTrainingProgramTask() { }

    internal static CompanyTrainingProgramTask Create(Guid programId, Guid projectId, string requirement) =>
        new()
        {
            ProgramId = programId,
            ProjectId = projectId,
            Requirement = requirement
        };

    internal void SetCompleted(bool isCompleted)
    {
        IsCompleted = isCompleted;
        CompletedAtUtc = isCompleted ? DateTimeOffset.UtcNow : null;
        MarkUpdated();
    }
}
