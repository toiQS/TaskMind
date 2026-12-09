namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffProjectMilestoneRequirement(
    Guid Id,
    string Title,
    int Weight,
    bool IsCompleted,
    string AssigneeName)
{
    public string StatusLabel => IsCompleted ? "Đã hoàn thành" : "Chưa hoàn thành";
}

