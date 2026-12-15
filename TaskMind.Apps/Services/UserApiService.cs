using System.Net.Http;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Services;

public sealed class UserApiService
{
    private readonly TaskMindApiClient _client;

    public static UserApiService Shared { get; } = new(TaskMindApiClient.Shared);

    internal UserApiService(TaskMindApiClient client) => _client = client;

    public async Task<UserProfileResponse> GetMyProfileAsync(CancellationToken cancellationToken = default) =>
        await _client.SendAuthenticatedAsync<UserProfileResponse>(
            HttpMethod.Get, "me/profile", cancellationToken: cancellationToken)
        ?? throw new TaskMindApiException("API không trả về hồ sơ cá nhân.");

    public async Task UpdateMyProfileAsync(
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        await _client.SendAuthenticatedAsync<object>(
            HttpMethod.Patch, "me/profile", request, cancellationToken);
    }

    public async Task<IReadOnlyList<UserSkillResponse>> GetMySkillsAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await _client.SendAuthenticatedAsync<UserSkillsResponse>(
            HttpMethod.Get, "me/skills", cancellationToken: cancellationToken);
        return result?.Items.ToArray() ?? throw new TaskMindApiException("API không trả về danh sách kỹ năng.");
    }

    public async Task<IReadOnlyList<SkillCatalogItemResponse>> GetSkillCatalogAsync(
        CancellationToken cancellationToken = default)
    {
        var items = new List<SkillCatalogItemResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _client.SendAuthenticatedAsync<SkillCatalogPageResponse>(
                HttpMethod.Get, $"skills?page={page}&pageSize=100", cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh mục kỹ năng.");
            items.AddRange(result.Items);
            totalCount = result.TotalCount;
            page++;
        } while (items.Count < totalCount);

        return items;
    }

    public async Task<UserSkillResponse> AddMySkillAsync(
        Guid skillId,
        string level,
        CancellationToken cancellationToken = default) =>
        await _client.SendAuthenticatedAsync<UserSkillResponse>(
            HttpMethod.Post, "me/skills", new AddUserSkillRequest(skillId, level), cancellationToken)
        ?? throw new TaskMindApiException("API không xác nhận việc thêm kỹ năng.");

    public async Task<Guid> CreateSkillLevelUpRequestAsync(
        Guid skillId,
        CancellationToken cancellationToken = default) =>
        RequireId(await _client.SendAuthenticatedAsync<Guid>(
            HttpMethod.Post,
            "me/skill-level-up-requests",
            new CreateSkillLevelUpRequest(skillId, "Assessment", null),
            cancellationToken), "API không xác nhận yêu cầu nâng cấp kỹ năng.");

    public async Task<IReadOnlyList<SkillLevelUpRequestResponse>> GetMySkillLevelUpRequestsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = new List<SkillLevelUpRequestResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _client.SendAuthenticatedAsync<SkillLevelUpRequestPageResponse>(
                HttpMethod.Get,
                $"me/skill-level-up-requests?page={page}&pageSize=100",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về yêu cầu nâng cấp kỹ năng.");
            items.AddRange(result.Items);
            totalCount = result.TotalCount;
            page++;
        } while (items.Count < totalCount);

        return items;
    }

    public async Task<IReadOnlyList<JobPostingResponse>> GetOpenJobPostingsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = new List<JobPostingResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _client.SendAuthenticatedAsync<JobPostingPageResponse>(
                HttpMethod.Get, $"job-postings?page={page}&pageSize=100", cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách tin tuyển dụng.");
            items.AddRange(result.Items);
            totalCount = result.TotalCount;
            page++;
        } while (items.Count < totalCount);

        return items;
    }

    public async Task<IReadOnlyList<MyJobApplicationResponse>> GetMyJobApplicationsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = new List<MyJobApplicationResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _client.SendAuthenticatedAsync<MyJobApplicationPageResponse>(
                HttpMethod.Get, $"me/job-applications?page={page}&pageSize=100", cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách hồ sơ ứng tuyển.");
            items.AddRange(result.Items);
            totalCount = result.TotalCount;
            page++;
        } while (items.Count < totalCount);

        return items;
    }

    public async Task<Guid> ApplyToJobAsync(Guid jobPostingId, CancellationToken cancellationToken = default) =>
        RequireId(await _client.SendAuthenticatedAsync<Guid>(
            HttpMethod.Post, $"job-postings/{jobPostingId}/applications", cancellationToken: cancellationToken),
            "API không xác nhận hồ sơ ứng tuyển.");

    public async Task<Guid> CreateReviewAsync(
        string targetType,
        Guid targetId,
        int rating,
        string comment,
        CancellationToken cancellationToken = default) =>
        RequireId(await _client.SendAuthenticatedAsync<Guid>(
            HttpMethod.Post, "reviews", new CreateReviewRequest(targetType, targetId, rating, comment), cancellationToken),
            "API không xác nhận đánh giá.");

    public async Task<IReadOnlyList<ReviewResponse>> GetUserReviewsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await GetAllReviewPagesAsync($"users/{userId}/reviews", cancellationToken);

    public async Task<IReadOnlyList<ReviewResponse>> GetCompanyReviewsAsync(
        Guid companyId,
        CancellationToken cancellationToken = default) =>
        await GetAllReviewPagesAsync($"companies/{companyId}/reviews", cancellationToken);

    private async Task<IReadOnlyList<ReviewResponse>> GetAllReviewPagesAsync(
        string path,
        CancellationToken cancellationToken)
    {
        var items = new List<ReviewResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _client.SendAuthenticatedAsync<ReviewPageResponse>(
                HttpMethod.Get, $"{path}?page={page}&pageSize=100", cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách đánh giá.");
            items.AddRange(result.Items);
            totalCount = result.TotalCount;
            page++;
        } while (items.Count < totalCount);

        return items;
    }

    private static Guid RequireId(Guid id, string message) =>
        id == Guid.Empty ? throw new TaskMindApiException(message) : id;

    public sealed record UserProfileResponse(
        Guid AccountId,
        string Email,
        string FirstName,
        string LastName,
        string FullName,
        string NickName,
        string Bio,
        string PhoneNumber,
        ProfileAddressResponse Address);

    public sealed record ProfileAddressResponse(string Street, string City, string Country);

    public sealed record UpdateUserProfileRequest(
        string? FirstName,
        string? LastName,
        string? NickName,
        string? Bio,
        string? PhoneNumber,
        string? Street,
        string? City,
        string? Country);

    public sealed record UserSkillResponse(
        Guid SkillId,
        string Name,
        string Category,
        string Level,
        int EndorsementCount);

    public sealed record SkillCatalogItemResponse(Guid Id, string Name, string Category);
    public sealed record JobPostingResponse(
        Guid Id,
        Guid CompanyId,
        string CompanyName,
        string Title,
        IReadOnlyCollection<Guid> RequiredSkillIds,
        string Status,
        DateTime CreatedAtUtc);
    public sealed record MyJobApplicationResponse(
        Guid Id,
        Guid JobPostingId,
        Guid CompanyId,
        string CompanyName,
        string JobTitle,
        string Status,
        DateTime AppliedAtUtc);
    public sealed record SkillLevelUpRequestResponse(
        Guid Id,
        Guid SkillId,
        string SkillName,
        string CurrentLevel,
        string RequestType,
        Guid? SubmissionId,
        string Status,
        string? RejectionReason);
    public sealed record ReviewResponse(
        Guid Id,
        string TargetType,
        Guid TargetId,
        Guid ReviewerAccountId,
        string ReviewerName,
        int Rating,
        string Comment,
        DateTime CreatedAtUtc);
    public sealed record CreateReviewRequest(string TargetType, Guid TargetId, int Rating, string? Comment);

    private sealed record UserSkillsResponse(IReadOnlyCollection<UserSkillResponse> Items);
    private sealed record SkillCatalogPageResponse(
        IReadOnlyCollection<SkillCatalogItemResponse> Items, int Page, int PageSize, int TotalCount);
    private sealed record SkillLevelUpRequestPageResponse(
        IReadOnlyCollection<SkillLevelUpRequestResponse> Items, int Page, int PageSize, int TotalCount);
    private sealed record JobPostingPageResponse(
        IReadOnlyCollection<JobPostingResponse> Items, int Page, int PageSize, int TotalCount);
    private sealed record MyJobApplicationPageResponse(
        IReadOnlyCollection<MyJobApplicationResponse> Items, int Page, int PageSize, int TotalCount);
    private sealed record ReviewPageResponse(
        IReadOnlyCollection<ReviewResponse> Items, int Page, int PageSize, int TotalCount, double? AverageRating);
    private sealed record AddUserSkillRequest(Guid SkillId, string Level);
    private sealed record CreateSkillLevelUpRequest(Guid SkillId, string RequestType, Guid? ApproverAccountId);
}
