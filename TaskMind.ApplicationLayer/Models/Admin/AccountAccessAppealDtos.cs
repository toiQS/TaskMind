using System.ComponentModel.DataAnnotations;

namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>Reason submitted by the owner of a restricted account to appeal its restriction.</summary>
public sealed record SubmitAccountAccessAppealRequest
{
    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Reason { get; init; }
}

/// <summary>Credentials and reason used to submit an appeal without an active account session.</summary>
public sealed record SubmitRestrictedAccountAccessAppealRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }

    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Reason { get; init; }
}

/// <summary>Account credentials used to read an appeal without an authenticated session.</summary>
public sealed record AccountAccessAppealCredentialRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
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
