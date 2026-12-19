using System.ComponentModel.DataAnnotations;

namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>Reason submitted by the owner of a restricted account to appeal its restriction.</summary>
public sealed record SubmitAccountAccessAppealRequest
{
    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Reason { get; init; }
}

/// <summary>Administrator decision and required explanation for an account access appeal.</summary>
public sealed record DecideAccountAccessAppealRequest
{
    [Required, StringLength(20)]
    public required string Decision { get; init; }

    [Required, StringLength(500, MinimumLength = 1)]
    public required string Reason { get; init; }
}

/// <summary>Account appeal details, including the owner, submitted account state, and decision.</summary>
public sealed record AccountAccessAppealResponse(
    Guid Id,
    Guid RequesterAccountId,
    string RequesterDisplayName,
    string RequesterEmail,
    Guid SubjectAccountId,
    string SubjectAccountName,
    string SubjectAccountEmail,
    string SubjectAccountRole,
    string AccountStatusAtSubmission,
    string Reason,
    string Status,
    DateTimeOffset SubmittedAtUtc,
    string? DecisionReason,
    DateTimeOffset? DecidedAtUtc,
    Guid? DecidedByAdminId);
