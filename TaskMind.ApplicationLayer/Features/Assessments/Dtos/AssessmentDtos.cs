namespace TaskMind.ApplicationLayer.Features.Assessments.Dtos;

/// <summary>Exposes a test paper and its questions to application clients.</summary>
public sealed class TestPaperDto
{
    public Guid Id { get; init; }
    public string OwnerType { get; init; } = string.Empty;
    public Guid OwnerId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public int DurationMinutes { get; init; }
    public DateTimeOffset? DueAtUtc { get; init; }
    public int QuestionCount { get; init; }
    public string Status { get; init; } = string.Empty;
    public IReadOnlyCollection<TestQuestionDto> Questions { get; init; } = Array.Empty<TestQuestionDto>();
}

/// <summary>Exposes the prompt, choices, and point value of a test question.</summary>
public sealed class TestQuestionDto
{
    public Guid Id { get; init; }
    public string Prompt { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Options { get; init; } = Array.Empty<string>();
    public decimal Points { get; init; }
}

/// <summary>Exposes a learner's submission, score, and grading status.</summary>
public sealed class SubmissionDto
{
    public Guid Id { get; init; }
    public Guid TestPaperId { get; init; }
    public string TestPaperTitle { get; init; } = string.Empty;
    public Guid UserId { get; init; }
    public decimal? Score { get; init; }
    public DateTime? SubmittedAtUtc { get; init; }
    public bool IsPassed { get; init; }
    public bool IsGraded { get; init; }
    public IReadOnlyCollection<SubmissionAnswerDto> Answers { get; init; } =
        Array.Empty<SubmissionAnswerDto>();
}

/// <summary>Shows a learner's selected option without exposing the answer key.</summary>
public sealed class SubmissionAnswerDto
{
    public Guid QuestionId { get; init; }
    public string Prompt { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Options { get; init; } = Array.Empty<string>();
    public int SelectedOptionIndex { get; init; }
    public string SelectedOption { get; init; } = string.Empty;
}

/// <summary>Provides the identifying and grading details used in submission lists.</summary>
public sealed class AssessmentSubmissionSummaryDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public decimal? Score { get; init; }
    public DateTime? SubmittedAtUtc { get; init; }
    public string Status { get; init; } = string.Empty;
}

/// <summary>Reports whether a certificate code is valid and its recipient details.</summary>
public sealed class CertificateVerificationDto
{
    public bool IsValid { get; init; }
    public string VerificationCode { get; init; } = string.Empty;
    public string RecipientName { get; init; } = string.Empty;
    public string? TestPaperTitle { get; init; }
    public DateTime IssuedAtUtc { get; init; }
}

/// <summary>Wraps a page of assessment results with paging totals.</summary>
public sealed class PagedAssessmentDto<T>
{
    public IReadOnlyCollection<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
}
