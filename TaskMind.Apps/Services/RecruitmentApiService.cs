using System.Net.Http;

namespace TaskMind.Apps.Services;

public interface IRecruitmentApiService
{
    Task<IReadOnlyList<RecruitmentApiService.JobPostingResponse>> ListCompanyJobPostingsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default);
    Task<Guid> CreateJobPostingAsync(
        Guid companyId,
        string title,
        IReadOnlyCollection<Guid> requiredSkillIds,
        CancellationToken cancellationToken = default);
    Task PublishAsync(Guid postingId, CancellationToken cancellationToken = default);
    Task CloseAsync(Guid postingId, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid postingId, string? reason, CancellationToken cancellationToken = default);
}

public sealed class RecruitmentApiService : IRecruitmentApiService
{
    private const int PageSize = 100;
    private readonly TaskMindApiClient _api;

    public static RecruitmentApiService Shared { get; } = new(TaskMindApiClient.Shared);

    private RecruitmentApiService(TaskMindApiClient api) => _api = api;

    public async Task<IReadOnlyList<JobPostingResponse>> ListCompanyJobPostingsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var postings = new List<JobPostingResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _api.SendAuthenticatedAsync<JobPostingPageResponse>(
                HttpMethod.Get,
                $"companies/{companyId}/job-postings?page={page}&pageSize={PageSize}",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách tin tuyển dụng.");
            postings.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (postings.Count < totalCount);

        return postings;
    }

    public async Task<Guid> CreateJobPostingAsync(
        Guid companyId,
        string title,
        IReadOnlyCollection<Guid> requiredSkillIds,
        CancellationToken cancellationToken = default)
    {
        var id = await _api.SendAuthenticatedAsync<Guid>(
            HttpMethod.Post,
            $"companies/{companyId}/job-postings",
            new JobPostingRequest(title, requiredSkillIds),
            cancellationToken);
        return id == Guid.Empty
            ? throw new TaskMindApiException("API không xác nhận việc tạo tin tuyển dụng.")
            : id;
    }

    public async Task UpdateDraftAsync(
        Guid postingId,
        string title,
        IReadOnlyCollection<Guid> requiredSkillIds,
        CancellationToken cancellationToken = default)
    {
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Patch,
            $"job-postings/{postingId}",
            new JobPostingRequest(title, requiredSkillIds),
            cancellationToken);
    }

    public async Task PublishAsync(Guid postingId, CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Post, $"job-postings/{postingId}/publish", cancellationToken: cancellationToken);

    public async Task CloseAsync(Guid postingId, CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Post, $"job-postings/{postingId}/close", cancellationToken: cancellationToken);

    public async Task CancelAsync(
        Guid postingId,
        string? reason,
        CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Post,
            $"job-postings/{postingId}/cancel",
            new CancelJobPostingRequest(reason),
            cancellationToken);

    public sealed record JobPostingResponse(
        Guid Id,
        Guid CompanyId,
        string CompanyName,
        string Title,
        IReadOnlyCollection<Guid> RequiredSkillIds,
        string Status,
        DateTime CreatedAtUtc);

    private sealed record JobPostingPageResponse(
        IReadOnlyCollection<JobPostingResponse> Items,
        int Page,
        int PageSize,
        int TotalCount);

    private sealed record JobPostingRequest(string Title, IReadOnlyCollection<Guid> RequiredSkillIds);
    private sealed record CancelJobPostingRequest(string? Reason);
}
