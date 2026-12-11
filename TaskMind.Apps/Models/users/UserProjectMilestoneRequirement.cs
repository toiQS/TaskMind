namespace TaskMind.Apps.Models.Users;

public sealed record UserProjectMilestoneRequirement(
    Guid Id,
    string Title,
    int Weight,
    bool IsCompleted)
{
    public string StatusLabel => IsCompleted ? "Đã hoàn thành" : "Chưa hoàn thành";
}
