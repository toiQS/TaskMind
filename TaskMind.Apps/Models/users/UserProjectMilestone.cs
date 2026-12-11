namespace TaskMind.Apps.Models.Users;

public sealed record UserProjectMilestone(
    string Title,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<UserProjectMilestoneRequirement> Requirements)
{
    public int TotalWeight => Requirements.Sum(requirement => requirement.Weight);
    public int CompletedWeight => Requirements
        .Where(requirement => requirement.IsCompleted)
        .Sum(requirement => requirement.Weight);
    public int ProgressPercent => TotalWeight == 0
        ? 0
        : (int)Math.Round((double)CompletedWeight / TotalWeight * 100, MidpointRounding.AwayFromZero);
    public string Status => ProgressPercent switch
    {
        0 => "Chưa bắt đầu",
        100 => "Hoàn thành",
        _ => "Đang thực hiện"
    };
    public string ProgressDetailsLabel =>
        $"{Requirements.Count(requirement => requirement.IsCompleted)}/{Requirements.Count} yêu cầu · " +
        $"{CompletedWeight}/{TotalWeight} điểm";
}
