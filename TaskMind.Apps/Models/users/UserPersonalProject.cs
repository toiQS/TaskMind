namespace TaskMind.Apps.Models.Users;

public sealed record UserPersonalProject(
    Guid Id,
    string Title,
    string Description,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool IsDeleted = false,
    DateTimeOffset? DeletedAt = null)
{
    public string DisplayStatus => IsDeleted ? "Đã xóa mềm" : Status;
    public string? SourceStorageRoot { get; init; }
    public string? SourceStorageType { get; init; }
    public bool IsApiBacked { get; init; }
    public IReadOnlyList<UserProjectMilestone> Milestones { get; init; } = [];

    public int ProgressPercent
    {
        get
        {
            var requirements = Milestones.SelectMany(milestone => milestone.Requirements).ToArray();
            var totalWeight = requirements.Sum(requirement => requirement.Weight);
            return totalWeight == 0
                ? 0
                : (int)Math.Round(
                    (double)requirements.Where(requirement => requirement.IsCompleted)
                        .Sum(requirement => requirement.Weight) / totalWeight * 100,
                    MidpointRounding.AwayFromZero);
        }
    }
}
