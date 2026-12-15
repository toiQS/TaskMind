using System.Net.Http;

namespace TaskMind.Apps.Services;

public sealed record RecruitmentAccessResponse(Guid? CompanyId, bool CanManageRecruitment);

public sealed record CompanyJobApplicationResponse(
    Guid Id,
    Guid JobPostingId,
    Guid UserId,
    string CandidateName,
    string JobTitle,
    string Status,
    DateTime AppliedAtUtc);

public interface IStaffRecruitmentApiService
{
    Task<RecruitmentAccessResponse> GetMyRecruitmentAccessAsync(
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CompanyJobApplicationResponse>> ListApplicationsAsync(
        Guid companyId, CancellationToken cancellationToken = default);
    Task TransitionApplicationAsync(
        Guid applicationId, string status, CancellationToken cancellationToken = default);
    Task<Guid> InviteSuccessfulApplicantAsync(
        Guid applicationId, CancellationToken cancellationToken = default);
}

public sealed class StaffRecruitmentApiService : IStaffRecruitmentApiService
{
    private const int PageSize = 100;
    private readonly TaskMindApiClient _api;

    public static StaffRecruitmentApiService Shared { get; } =
        new(TaskMindApiClient.Shared);

    public StaffRecruitmentApiService(TaskMindApiClient api) =>
        _api = api ?? throw new ArgumentNullException(nameof(api));

    public async Task<RecruitmentAccessResponse> GetMyRecruitmentAccessAsync(
        CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<RecruitmentAccessResponse>(
            HttpMethod.Get,
            "me/recruitment-access",
            cancellationToken: cancellationToken)
        ?? throw new TaskMindApiException("API không trả về thông tin quyền tuyển dụng.");

    public async Task<IReadOnlyList<CompanyJobApplicationResponse>> ListApplicationsAsync(
        Guid companyId, CancellationToken cancellationToken = default)
    {
        var applications = new List<CompanyJobApplicationResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _api.SendAuthenticatedAsync<CompanyJobApplicationPageResponse>(
                HttpMethod.Get,
                $"companies/{companyId}/job-applications?page={page}&pageSize={PageSize}",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách hồ sơ ứng tuyển.");
            applications.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (applications.Count < totalCount);

        return applications;
    }

    public async Task TransitionApplicationAsync(
        Guid applicationId, string status, CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Post,
            $"job-applications/{applicationId}/status-transitions",
            new TransitionApplicationRequest(status),
            cancellationToken);

    public async Task<Guid> InviteSuccessfulApplicantAsync(
        Guid applicationId, CancellationToken cancellationToken = default)
    {
        var invitationId = await _api.SendAuthenticatedAsync<Guid>(
            HttpMethod.Post,
            $"job-applications/{applicationId}/staff-invitations",
            cancellationToken: cancellationToken);
        return invitationId == Guid.Empty
            ? throw new TaskMindApiException("API không xác nhận lời mời nhân sự.")
            : invitationId;
    }

    private sealed record CompanyJobApplicationPageResponse(
        IReadOnlyCollection<CompanyJobApplicationResponse> Items,
        int Page,
        int PageSize,
        int TotalCount);

    private sealed record TransitionApplicationRequest(string Status);
}
