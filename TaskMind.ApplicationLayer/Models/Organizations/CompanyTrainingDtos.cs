using System.ComponentModel.DataAnnotations;

namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>A project-linked step proposed as part of a company training program.</summary>
public sealed record CompanyTrainingTaskRequest
{
    [Required]
    public required Guid ProjectId { get; init; }

    [Required, StringLength(1000, MinimumLength = 1)]
    public required string Requirement { get; init; }
}

/// <summary>Content submitted by a company trainer for review.</summary>
public sealed record SubmitCompanyTrainingProgramRequest
{
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Title { get; init; }

    [Required, StringLength(200, MinimumLength = 1)]
    public required string Topic { get; init; }

    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Requirements { get; init; }

    [Required, MinLength(1), MaxLength(500)]
    public required IReadOnlyList<CompanyTrainingTaskRequest> Tasks { get; init; }
}

/// <summary>Reason supplied by an administrator when rejecting a training program.</summary>
public sealed record RejectCompanyTrainingProgramRequest
{
    [Required, StringLength(500, MinimumLength = 1)]
    public required string Reason { get; init; }
}

/// <summary>Staff member selected to receive an approved training program.</summary>
public sealed record AssignCompanyTrainingProgramRequest
{
    [Required]
    public required Guid StaffId { get; init; }
}

/// <summary>Completion state submitted by the staff member assigned to a training program.</summary>
public sealed record UpdateCompanyTrainingTaskRequest(bool IsCompleted);

/// <summary>A training program and its review, assignment, and task progress state.</summary>
public sealed record CompanyTrainingProgramResponse(
    Guid Id,
    Guid CompanyId,
    string Title,
    string Topic,
    string Requirements,
    string Status,
    int? SequenceNumber,
    string CreatedBy,
    DateTimeOffset SubmittedAtUtc,
    string? ReviewNote,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc,
    Guid? AssignedStaffId,
    string? AssignedStaff,
    DateTimeOffset? AssignedAtUtc,
    int CompletedTaskCount,
    int ProgressPercent,
    bool IsComplete,
    IReadOnlyList<CompanyTrainingTaskResponse> Tasks);

/// <summary>A training step linked to a company project.</summary>
public sealed record CompanyTrainingTaskResponse(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Requirement,
    bool IsCompleted,
    DateTimeOffset? CompletedAtUtc);
