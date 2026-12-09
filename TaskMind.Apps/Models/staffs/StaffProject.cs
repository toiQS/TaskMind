namespace TaskMind.Apps.Models.Staffs;

public sealed record 
    StaffProject(
    Guid Id,
    string Title,
    string Description,
    string Role,
    string Status,
    string UpdatedAt,
    int ProgressPercent,
    IReadOnlyList<StaffProjectMember> Members,
    IReadOnlyList<StaffProjectMilestone> Milestones,
    IReadOnlyList<StaffProjectEnvironment> Environments,
    string? StorageType = null,
    string? StorageRoot = null,
    bool IsSourceCloned = true);

