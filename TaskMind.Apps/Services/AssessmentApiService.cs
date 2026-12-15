using System.Net.Http;
using System.Text.Json;

namespace TaskMind.Apps.Services;

/// <summary>Assessment-only typed access to the authenticated assessment API routes.</summary>
public sealed class AssessmentApiService
{
    private const int PageSize = 100;
    private readonly TaskMindApiClient _api;

    public static AssessmentApiService Shared { get; } = new(TaskMindApiClient.Shared);

    private AssessmentApiService(TaskMindApiClient api) => _api = api;

    public async Task<IReadOnlyList<AssessmentApiPaper>> ListAvailablePapersAsync(
        CancellationToken cancellationToken = default) =>
        await ReadAllPagesAsync<AssessmentApiPaper>(
            "test-papers/available", cancellationToken);

    public async Task<IReadOnlyList<AssessmentApiPaper>> ListManagedPapersAsync(
        CancellationToken cancellationToken = default) =>
        await ReadAllPagesAsync<AssessmentApiPaper>(
            "me/test-papers", cancellationToken);

    public Task<AssessmentApiPaper?> GetPaperAsync(
        Guid paperId,
        CancellationToken cancellationToken = default) =>
        _api.SendAuthenticatedAsync<AssessmentApiPaper>(
            HttpMethod.Get, $"test-papers/{paperId}", cancellationToken: cancellationToken);

    public async Task<IReadOnlyList<AssessmentApiSubmissionSummary>> ListMySubmissionsAsync(
        CancellationToken cancellationToken = default) =>
        await ReadAllPagesAsync<AssessmentApiSubmissionSummary>(
            "me/submissions", cancellationToken);

    public async Task<IReadOnlyList<AssessmentApiSubmissionSummary>> ListPaperSubmissionsAsync(
        Guid paperId,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var path = $"test-papers/{paperId}/submissions";
        if (!string.IsNullOrWhiteSpace(status))
            path += $"?status={Uri.EscapeDataString(status)}";
        return await ReadAllPagesAsync<AssessmentApiSubmissionSummary>(path, cancellationToken);
    }

    public Task<AssessmentApiSubmission?> GetSubmissionAsync(
        Guid submissionId,
        CancellationToken cancellationToken = default) =>
        _api.SendAuthenticatedAsync<AssessmentApiSubmission>(
            HttpMethod.Get, $"submissions/{submissionId}", cancellationToken: cancellationToken);

    public Task<AssessmentApiSubmission?> CreateSubmissionAsync(
        Guid paperId,
        CancellationToken cancellationToken = default) =>
        _api.SendAuthenticatedAsync<AssessmentApiSubmission>(
            HttpMethod.Post, $"test-papers/{paperId}/submissions", cancellationToken: cancellationToken);

    public async Task SaveAnswersAsync(
        Guid submissionId,
        IReadOnlyCollection<AssessmentApiAnswerRequest> answers,
        CancellationToken cancellationToken = default)
    {
        await _api.SendAuthenticatedAsync<JsonElement>(
            HttpMethod.Put,
            $"submissions/{submissionId}/answers",
            new { Answers = answers },
            cancellationToken);
    }

    public Task<AssessmentApiSubmission?> SubmitSubmissionAsync(
        Guid submissionId,
        CancellationToken cancellationToken = default) =>
        _api.SendAuthenticatedAsync<AssessmentApiSubmission>(
            HttpMethod.Post, $"submissions/{submissionId}/submit", cancellationToken: cancellationToken);

    public Task<AssessmentApiSubmission?> GradeSubmissionAsync(
        Guid submissionId,
        decimal score,
        CancellationToken cancellationToken = default) =>
        _api.SendAuthenticatedAsync<AssessmentApiSubmission>(
            HttpMethod.Post,
            $"submissions/{submissionId}/grades",
            new { Score = score },
            cancellationToken);

    public Task<AssessmentApiPaper?> CreatePaperAsync(
        string ownerType,
        Guid ownerId,
        string title,
        int durationMinutes,
        CancellationToken cancellationToken = default)
    {
        var ownerRoute = ownerType switch
        {
            "Company" => "companies",
            "School" => "schools",
            _ => throw new ArgumentOutOfRangeException(nameof(ownerType), ownerType, "Invalid assessment owner type.")
        };
        return _api.SendAuthenticatedAsync<AssessmentApiPaper>(
            HttpMethod.Post,
            $"{ownerRoute}/{ownerId}/test-papers",
            new { Title = title, DurationMinutes = durationMinutes },
            cancellationToken);
    }

    public Task<AssessmentApiPaper?> UpdatePaperAsync(
        Guid paperId,
        string title,
        int durationMinutes,
        CancellationToken cancellationToken = default) =>
        _api.SendAuthenticatedAsync<AssessmentApiPaper>(
            HttpMethod.Patch,
            $"test-papers/{paperId}",
            new { Title = title, DurationMinutes = durationMinutes },
            cancellationToken);

    public Task<AssessmentApiQuestion?> AddQuestionAsync(
        Guid paperId,
        string prompt,
        IReadOnlyCollection<string> options,
        int correctOptionIndex,
        decimal points,
        CancellationToken cancellationToken = default) =>
        _api.SendAuthenticatedAsync<AssessmentApiQuestion>(
            HttpMethod.Post,
            $"test-papers/{paperId}/questions",
            new { Prompt = prompt, Options = options, CorrectOptionIndex = correctOptionIndex, Points = points },
            cancellationToken);

    private async Task<IReadOnlyList<T>> ReadAllPagesAsync<T>(
        string path,
        CancellationToken cancellationToken)
    {
        var items = new List<T>();
        var page = 1;
        int totalCount;
        do
        {
            var separator = path.Contains('?') ? "&" : "?";
            var response = await _api.SendAuthenticatedAsync<AssessmentApiPage<T>>(
                HttpMethod.Get,
                $"{path}{separator}page={page}&pageSize={PageSize}",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API assessment không trả về danh sách.");
            items.AddRange(response.Items);
            totalCount = response.TotalCount;
            page++;
        } while (items.Count < totalCount);

        return items;
    }
}

public sealed class AssessmentApiPaper
{
    public Guid Id { get; init; }
    public string OwnerType { get; init; } = string.Empty;
    public Guid OwnerId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int DurationMinutes { get; init; }
    public IReadOnlyCollection<AssessmentApiQuestion> Questions { get; init; } =
        Array.Empty<AssessmentApiQuestion>();
}

public sealed class AssessmentApiQuestion
{
    public Guid Id { get; init; }
    public string Prompt { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Options { get; init; } = Array.Empty<string>();
    public decimal Points { get; init; }
}

public sealed class AssessmentApiSubmissionSummary
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public decimal? Score { get; init; }
    public DateTime? SubmittedAtUtc { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class AssessmentApiSubmission
{
    public Guid Id { get; init; }
    public Guid TestPaperId { get; init; }
    public string TestPaperTitle { get; init; } = string.Empty;
    public Guid UserId { get; init; }
    public decimal? Score { get; init; }
    public DateTime? SubmittedAtUtc { get; init; }
    public bool IsPassed { get; init; }
    public bool IsGraded { get; init; }
    public IReadOnlyCollection<AssessmentApiAnswer> Answers { get; init; } = Array.Empty<AssessmentApiAnswer>();
}

public sealed class AssessmentApiAnswer
{
    public Guid QuestionId { get; init; }
    public string Prompt { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Options { get; init; } = Array.Empty<string>();
    public int SelectedOptionIndex { get; init; }
    public string SelectedOption { get; init; } = string.Empty;
}

public sealed record AssessmentApiAnswerRequest(Guid QuestionId, int SelectedOptionIndex);

public sealed class AssessmentApiPage<T>
{
    public IReadOnlyCollection<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
}
