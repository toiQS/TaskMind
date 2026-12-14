namespace TaskMind.ApplicationLayer.Features.Skills.Dtos;

/// <summary>An approved catalog skill and its category.</summary>
public sealed class SkillCatalogItemDto
{
    /// <summary>Identifier of the approved catalog skill.</summary>
    public Guid Id { get; init; }
    /// <summary>Display name of the approved skill.</summary>
    public string Name { get; init; } = string.Empty;
    /// <summary>Category assigned to the approved skill.</summary>
    public string Category { get; init; } = string.Empty;
    /// <summary>Identifiers of skills associated as related skills.</summary>
    public IReadOnlyCollection<Guid> RelatedSkillIds { get; init; } = Array.Empty<Guid>();
}

/// <summary>A user skill with proficiency level and endorsement details.</summary>
public sealed class UserSkillDto
{
    /// <summary>Identifier of the skill held by the user.</summary>
    public Guid SkillId { get; init; }
    /// <summary>Display name of the user's skill.</summary>
    public string Name { get; init; } = string.Empty;
    /// <summary>Category assigned to the skill.</summary>
    public string Category { get; init; } = string.Empty;
    /// <summary>Current proficiency level recorded for the user.</summary>
    public string Level { get; init; } = string.Empty;
    /// <summary>Number of endorsements the skill has received.</summary>
    public int EndorsementCount { get; init; }
    /// <summary>Account identifiers of users who endorsed the skill.</summary>
    public IReadOnlyCollection<Guid> EndorserIds { get; init; } = Array.Empty<Guid>();
}

/// <summary>The collection of skills associated with a user.</summary>
public sealed class UserSkillsDto
{
    /// <summary>Skills associated with the user.</summary>
    public IReadOnlyCollection<UserSkillDto> Items { get; init; } = Array.Empty<UserSkillDto>();
}

/// <summary>A historical change or workflow event for a user skill.</summary>
public sealed class SkillHistoryItemDto
{
    /// <summary>Identifier of this skill history entry.</summary>
    public Guid Id { get; init; }
    /// <summary>Identifier of the skill affected by this entry.</summary>
    public Guid SkillId { get; init; }
    /// <summary>Name of the affected skill, when available.</summary>
    public string? SkillName { get; init; }
    /// <summary>Workflow or source that produced the skill change.</summary>
    public string ChangeSource { get; init; } = string.Empty;
    /// <summary>Proficiency level before the change, when applicable.</summary>
    public string? LevelBefore { get; init; }
    /// <summary>Proficiency level after the change, when applicable.</summary>
    public string? LevelAfter { get; init; }
    /// <summary>Whether this entry records a newly added skill.</summary>
    public bool IsNewlyAdded { get; init; }
    /// <summary>Account identifier responsible for the recorded change.</summary>
    public Guid ResponsibleAccountId { get; init; }
    /// <summary>Company associated with the change, when applicable.</summary>
    public Guid? CompanyId { get; init; }
    /// <summary>Project associated with the change, when applicable.</summary>
    public Guid? ProjectId { get; init; }
    /// <summary>Start of the related skill tenure, when recorded.</summary>
    public DateTimeOffset? TenureStartUtc { get; init; }
    /// <summary>End of the related skill tenure, when recorded.</summary>
    public DateTimeOffset? TenureEndUtc { get; init; }
    /// <summary>Evidence recorded for the skill history entry.</summary>
    public string EvidenceDescription { get; init; } = string.Empty;
    /// <summary>Assessment submission associated with the entry, when any.</summary>
    public Guid? RelatedSubmissionId { get; init; }
    /// <summary>Workflow request associated with the entry, when any.</summary>
    public Guid? RelatedRequestId { get; init; }
    /// <summary>Outcome of the skill-related workflow.</summary>
    public string Outcome { get; init; } = string.Empty;
    /// <summary>Reason recorded if the request was rejected.</summary>
    public string? RejectionReason { get; init; }
    /// <summary>UTC timestamp when this history entry was created.</summary>
    public DateTimeOffset CreatedAtUtc { get; init; }
}

/// <summary>A page of results with paging metadata.</summary>
public sealed class PagedResultDto<T>
{
    /// <summary>Results included on the current page.</summary>
    public IReadOnlyCollection<T> Items { get; init; } = Array.Empty<T>();
    /// <summary>One-based page number returned.</summary>
    public int Page { get; init; }
    /// <summary>Maximum number of results requested per page.</summary>
    public int PageSize { get; init; }
    /// <summary>Total number of matching results across all pages.</summary>
    public int TotalCount { get; init; }
}