namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffProjectMilestone(
    string Title,
    string UpdatedAt,
    IReadOnlyList<StaffProjectMilestoneRequirement> Requirements)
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
        $"{Requirements.Count(requirement => requirement.IsCompleted)}/{Requirements.Count} yêu cầu · {CompletedWeight}/{TotalWeight} điểm";
    public string AssigneesLabel => Requirements
        .Select(requirement => requirement.AssigneeName)
        .Where(name => !string.IsNullOrWhiteSpace(name))
        .Distinct(StringComparer.Ordinal)
        .ToArray() is { Length: > 0 } assignees
        ? string.Join(", ", assignees)
        : "Chưa phân công";
}

