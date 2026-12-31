namespace TaskMind.ApplicationLayer.Features.Auths.Dtos;

/// <summary>A page of the signed-in user's assessment submissions.</summary>
public sealed class PersonalSubmissionsDto
{
    /// <summary>Assessment submissions on the current page.</summary>
    public IReadOnlyCollection<PersonalSubmissionDto> Items { get; init; } = Array.Empty<PersonalSubmissionDto>();
    /// <summary>One-based page number returned.</summary>
    public int Page { get; init; }
    /// <summary>Maximum number of submissions requested per page.</summary>
    public int PageSize { get; init; }
    /// <summary>Total matching submissions across all pages.</summary>
    public int TotalCount { get; init; }
}

/// <summary>Summary details for one of the signed-in user's submissions.</summary>
public sealed class PersonalSubmissionDto
{
    /// <summary>Identifier of the assessment submission.</summary>
    public Guid Id { get; init; }
    /// <summary>Identifier of the submitted test paper.</summary>
    public Guid TestPaperId { get; init; }
    /// <summary>Title of the submitted test paper.</summary>
    public string TestPaperTitle { get; init; } = string.Empty;
    /// <summary>Type of entity that owns the submission.</summary>
    public string OwnerType { get; init; } = string.Empty;
    /// <summary>Identifier of the submission owner.</summary>
    public Guid OwnerId { get; init; }
    /// <summary>Score earned, when graded.</summary>
    public decimal? Score { get; init; }
    /// <summary>UTC time when the submission was submitted, if submitted.</summary>
    public DateTime? SubmittedAtUtc { get; init; }
    /// <summary>Current workflow status of the submission.</summary>
    public string Status { get; init; } = string.Empty;
}

/// <summary>A page of certificates earned by the signed-in user.</summary>
public sealed class PersonalCertificatesDto
{
    /// <summary>Certificates on the current page.</summary>
    public IReadOnlyCollection<PersonalCertificateDto> Items { get; init; } = Array.Empty<PersonalCertificateDto>();
    /// <summary>One-based page number returned.</summary>
    public int Page { get; init; }
    /// <summary>Maximum number of certificates requested per page.</summary>
    public int PageSize { get; init; }
    /// <summary>Total matching certificates across all pages.</summary>
    public int TotalCount { get; init; }
}

/// <summary>Summary details for one certificate earned by the signed-in user.</summary>
public sealed class PersonalCertificateDto
{
    /// <summary>Identifier of the certificate.</summary>
    public Guid Id { get; init; }
    /// <summary>Assessment submission that earned the certificate, when linked.</summary>
    public Guid? SubmissionId { get; init; }
    /// <summary>Code used to verify the certificate.</summary>
    public string VerificationCode { get; init; } = string.Empty;
    /// <summary>UTC time when the certificate was issued.</summary>
    public DateTime IssuedAtUtc { get; init; }
}

/// <summary>The signed-in user's job applications and paging details.</summary>
public sealed class PersonalJobApplicationsDto
{
    /// <summary>Job applications on the current page.</summary>
    public IReadOnlyCollection<PersonalJobApplicationDto> Items { get; init; } = Array.Empty<PersonalJobApplicationDto>();
    /// <summary>One-based page number returned.</summary>
    public int Page { get; init; }
    /// <summary>Maximum number of applications requested per page.</summary>
    public int PageSize { get; init; }
    /// <summary>Total matching applications across all pages.</summary>
    public int TotalCount { get; init; }
}

/// <summary>Summary details for one of the signed-in user's job applications.</summary>
public sealed class PersonalJobApplicationDto
{
    /// <summary>Identifier of the job application.</summary>
    public Guid Id { get; init; }
    /// <summary>Identifier of the job posting applied to.</summary>
    public Guid JobPostingId { get; init; }
    /// <summary>Identifier of the company that owns the job posting.</summary>
    public Guid CompanyId { get; init; }
    /// <summary>Name of the company that owns the job posting.</summary>
    public string CompanyName { get; init; } = string.Empty;
    /// <summary>Title of the job posting applied to.</summary>
    public string JobTitle { get; init; } = string.Empty;
    /// <summary>Current workflow status of the application.</summary>
    public string Status { get; init; } = string.Empty;
    /// <summary>UTC time when the application was submitted.</summary>
    public DateTime AppliedAtUtc { get; init; }
}

/// <summary>A page of notifications belonging to the signed-in user.</summary>
public sealed class PersonalNotificationsDto
{
    /// <summary>Notifications on the current page.</summary>
    public IReadOnlyCollection<PersonalNotificationDto> Items { get; init; } = Array.Empty<PersonalNotificationDto>();
    /// <summary>One-based page number returned.</summary>
    public int Page { get; init; }
    /// <summary>Maximum number of notifications requested per page.</summary>
    public int PageSize { get; init; }
    /// <summary>Total matching notifications across all pages.</summary>
    public int TotalCount { get; init; }
}

/// <summary>Summary details and read state for a user notification.</summary>
public sealed class PersonalNotificationDto
{
    /// <summary>Identifier of the notification.</summary>
    public Guid Id { get; init; }
    /// <summary>Notification title.</summary>
    public string Title { get; init; } = string.Empty;
    /// <summary>Notification message text.</summary>
    public string Message { get; init; } = string.Empty;
    /// <summary>Notification category or event type.</summary>
    public string Type { get; init; } = string.Empty;
    /// <summary>Whether the notification has been marked as read.</summary>
    public bool IsRead { get; init; }
    /// <summary>UTC time when the notification was created.</summary>
    public DateTime CreatedAtUtc { get; init; }
}

/// <summary>A page of level-up requests belonging to the signed-in user.</summary>
public sealed class PersonalSkillLevelUpRequestsDto
{
    /// <summary>Skill level-up requests on the current page.</summary>
    public IReadOnlyCollection<PersonalSkillLevelUpRequestDto> Items { get; init; } =
        Array.Empty<PersonalSkillLevelUpRequestDto>();
    /// <summary>One-based page number returned.</summary>
    public int Page { get; init; }
    /// <summary>Maximum number of requests requested per page.</summary>
    public int PageSize { get; init; }
    /// <summary>Total matching requests across all pages.</summary>
    public int TotalCount { get; init; }
}

/// <summary>Summary details and workflow state for one personal level-up request.</summary>
public sealed class PersonalSkillLevelUpRequestDto
{
    /// <summary>Identifier of the level-up request.</summary>
    public Guid Id { get; init; }
    /// <summary>Identifier of the skill whose level is being reviewed.</summary>
    public Guid SkillId { get; init; }
    /// <summary>Name of the skill whose level is being reviewed.</summary>
    public string SkillName { get; init; } = string.Empty;
    /// <summary>Current proficiency level recorded for the skill.</summary>
    public string CurrentLevel { get; init; } = string.Empty;
    /// <summary>Account identifier of the designated approver.</summary>
    public Guid? ApproverAccountId { get; init; }
    /// <summary>Type of level-up workflow requested.</summary>
    public string RequestType { get; init; } = string.Empty;
    /// <summary>Assessment submission linked as evidence, when available.</summary>
    public Guid? SubmissionId { get; init; }
    /// <summary>Current decision status of the request.</summary>
    public string Status { get; init; } = string.Empty;
    /// <summary>Reason recorded if the request was rejected.</summary>
    public string? RejectionReason { get; init; }
}
