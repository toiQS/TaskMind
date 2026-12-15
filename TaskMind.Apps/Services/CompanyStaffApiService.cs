using System.Net.Http;

namespace TaskMind.Apps.Services;

public sealed record StaffResponse(
    Guid AccountId,
    Guid LinkedUserId,
    string FirstName,
    string LastName,
    string NickName,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LeftAtUtc,
    bool CanManageRecruitment);

public interface ICompanyStaffApiService
{
    Task<IReadOnlyList<StaffResponse>> ListStaffAsync(
        Guid companyId, CancellationToken cancellationToken = default);
    Task SetRecruitmentPermissionAsync(
        Guid companyId,
        Guid staffId,
        bool canManageRecruitment,
        CancellationToken cancellationToken = default);
    Task DeactivateAsync(
        Guid companyId, Guid staffId, CancellationToken cancellationToken = default);
}

public sealed class CompanyStaffApiService : ICompanyStaffApiService
{
    private const int PageSize = 100;
    private readonly TaskMindApiClient _api;

    public static CompanyStaffApiService Shared { get; } =
        new(TaskMindApiClient.Shared);

    public CompanyStaffApiService(TaskMindApiClient api) =>
        _api = api ?? throw new ArgumentNullException(nameof(api));

    public async Task<IReadOnlyList<StaffResponse>> ListStaffAsync(
        Guid companyId, CancellationToken cancellationToken = default)
    {
        var staff = new List<StaffResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _api.SendAuthenticatedAsync<StaffPageResponse>(
                HttpMethod.Get,
                $"companies/{companyId}/staff?page={page}&pageSize={PageSize}",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách nhân sự.");
            staff.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (staff.Count < totalCount);

        return staff;
    }

    public async Task SetRecruitmentPermissionAsync(
        Guid companyId,
        Guid staffId,
        bool canManageRecruitment,
        CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Patch,
            $"companies/{companyId}/staff/{staffId}/recruitment-permission",
            new SetRecruitmentPermissionRequest(canManageRecruitment),
            cancellationToken);

    public async Task DeactivateAsync(
        Guid companyId, Guid staffId, CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Post,
            $"companies/{companyId}/staff/{staffId}/deactivation",
            cancellationToken: cancellationToken);

    private sealed record StaffPageResponse(
        IReadOnlyCollection<StaffResponse> Items,
        int Page,
        int PageSize,
        int TotalCount);

    private sealed record SetRecruitmentPermissionRequest(bool CanManageRecruitment);
}
