using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

public sealed class ProjectMilestone
{
    [System.ComponentModel.DataAnnotations.Key]
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProjectId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(ProjectId))]
    public Project Project { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public DateTimeOffset? DueAtUtc { get; private set; }

    private readonly List<ProjectMilestoneRequirement> _requirements = new();
    public IReadOnlyCollection<ProjectMilestoneRequirement> Requirements => _requirements.AsReadOnly();

    public int TotalWeight => _requirements.Sum(item => item.Weight);
    public int CompletedWeight => _requirements.Where(item => item.IsCompleted).Sum(item => item.Weight);
    public int ProgressPercent => TotalWeight == 0
        ? 0
        : (int)Math.Round(CompletedWeight * 100d / TotalWeight, MidpointRounding.AwayFromZero);

    private ProjectMilestone() { }

    private ProjectMilestone(Guid projectId, string title, DateTimeOffset? dueAtUtc)
    {
        ProjectId = projectId;
        Title = title.Trim();
        DueAtUtc = dueAtUtc?.ToUniversalTime();
    }

    public static Result<ProjectMilestone> Create(
        Guid projectId,
        string title,
        DateTimeOffset? dueAtUtc,
        IEnumerable<ProjectMilestoneRequirementInput>? requirements = null)
    {
        if (projectId == Guid.Empty)
            return Result<ProjectMilestone>.Failure("ProjectId không hợp lệ.");
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
            return Result<ProjectMilestone>.Failure("Tên giai đoạn bắt buộc và tối đa 200 ký tự.");

        var inputs = requirements?.ToArray() ?? Array.Empty<ProjectMilestoneRequirementInput>();
        if (inputs.Length > 500 || inputs.Any(item => item is null))
            return Result<ProjectMilestone>.Failure("Danh sách yêu cầu giai đoạn không hợp lệ.");
        if (inputs.Any(item => !ProjectMilestoneRequirement.IsValid(item)))
            return Result<ProjectMilestone>.Failure("Mỗi yêu cầu cần tiêu đề hợp lệ và trọng số từ 1 đến 10.");

        var milestone = new ProjectMilestone(projectId, title, dueAtUtc);
        milestone._requirements.AddRange(inputs.Select(item => ProjectMilestoneRequirement.Create(
            milestone.Id, item.Title, item.Weight, item.AssigneeAccountId)));
        return Result<ProjectMilestone>.Success(milestone);
    }

    public Result UpdateDetails(string title, DateTimeOffset? dueAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
            return Result.Failure("Tên giai đoạn bắt buộc và tối đa 200 ký tự.");
        Title = title.Trim();
        DueAtUtc = dueAtUtc?.ToUniversalTime();
        return Result.Success();
    }

    public Result<ProjectMilestoneRequirement> AddRequirement(
        string title,
        int weight,
        Guid? assigneeAccountId = null)
    {
        var input = new ProjectMilestoneRequirementInput(title, weight, assigneeAccountId);
        if (!ProjectMilestoneRequirement.IsValid(input))
            return Result<ProjectMilestoneRequirement>.Failure("Mỗi yêu cầu cần tiêu đề hợp lệ và trọng số từ 1 đến 10.");
        if (assigneeAccountId == Guid.Empty)
            return Result<ProjectMilestoneRequirement>.Failure("AssigneeAccountId không hợp lệ.");

        var requirement = ProjectMilestoneRequirement.Create(Id, title, weight, assigneeAccountId);
        _requirements.Add(requirement);
        return Result<ProjectMilestoneRequirement>.Success(requirement);
    }

    public Result RemoveRequirement(Guid requirementId)
    {
        if (_requirements.RemoveAll(item => item.Id == requirementId) == 0)
            return Result.Failure("Không tìm thấy yêu cầu trong giai đoạn.");
        return Result.Success();
    }

    public Result SetRequirementCompletion(Guid requirementId, bool isCompleted)
    {
        var requirement = _requirements.SingleOrDefault(item => item.Id == requirementId);
        return requirement is null
            ? Result.Failure("Không tìm thấy yêu cầu trong giai đoạn.")
            : requirement.SetCompletion(isCompleted);
    }
}

public sealed record ProjectMilestoneRequirementInput(
    string Title,
    int Weight,
    Guid? AssigneeAccountId = null);

public sealed class ProjectMilestoneRequirement
{
    [System.ComponentModel.DataAnnotations.Key]
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MilestoneId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public int Weight { get; private set; }
    public Guid? AssigneeAccountId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(AssigneeAccountId))]
    public Account? AssigneeAccount { get; private set; }
    public bool IsCompleted { get; private set; }

    private ProjectMilestoneRequirement() { }

    private ProjectMilestoneRequirement(
        Guid milestoneId,
        string title,
        int weight,
        Guid? assigneeAccountId)
    {
        MilestoneId = milestoneId;
        Title = title.Trim();
        Weight = weight;
        AssigneeAccountId = assigneeAccountId;
    }

    internal static bool IsValid(ProjectMilestoneRequirementInput input) =>
        !string.IsNullOrWhiteSpace(input.Title) &&
        input.Title.Length <= 300 &&
        input.Weight is >= 1 and <= 10 &&
        input.AssigneeAccountId != Guid.Empty;

    internal static ProjectMilestoneRequirement Create(
        Guid milestoneId,
        string title,
        int weight,
        Guid? assigneeAccountId) =>
        new(milestoneId, title, weight, assigneeAccountId);

    internal Result SetCompletion(bool isCompleted)
    {
        IsCompleted = isCompleted;
        return Result.Success();
    }
}
