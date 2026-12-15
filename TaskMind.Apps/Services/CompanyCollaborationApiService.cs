using System.Net.Http;

namespace TaskMind.Apps.Services;

public interface ICompanyCollaborationApi
{
    Task<IReadOnlyList<CompanyCollaborationApiService.CompanyCollaborationResponse>> ListIncomingAsync(
        Guid companyId,
        CancellationToken cancellationToken = default);
    Task DecideAsync(
        Guid companyId,
        Guid requestId,
        string status,
        string? reason = null,
        CancellationToken cancellationToken = default);
}

public sealed class CompanyCollaborationApiService : ICompanyCollaborationApi
{
    public static CompanyCollaborationApiService Shared { get; } = new();

    private CompanyCollaborationApiService()
    {
    }

    public async Task<IReadOnlyList<CompanyCollaborationResponse>> ListIncomingAsync(
        Guid companyId,
        CancellationToken cancellationToken = default)
    {
        var result = await TaskMindApiClient.Shared.SendAuthenticatedAsync<CompanyCollaborationListResponse>(
            HttpMethod.Get,
            $"companies/{companyId}/collaboration-requests",
            cancellationToken: cancellationToken)
            ?? throw new TaskMindApiException("API không trả về danh sách yêu cầu hợp tác.");
        return result.Items.ToArray();
    }

    public async Task DecideAsync(
        Guid companyId,
        Guid requestId,
        string status,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        await TaskMindApiClient.Shared.SendAuthenticatedAsync<object>(
            HttpMethod.Patch,
            $"companies/{companyId}/collaboration-requests/{requestId}/decision",
            new DecideCompanyCollaborationRequest(status, reason),
            cancellationToken);
    }

    public sealed record CompanyCollaborationResponse(
        Guid Id,
        Guid SenderCompanyId,
        string SenderCompanyName,
        Guid RecipientCompanyId,
        Guid? ProjectId,
        string Type,
        string Title,
        string Description,
        string Status,
        string DecisionReason,
        DateTimeOffset CreatedAtUtc);

    private sealed record CompanyCollaborationListResponse(
        IReadOnlyCollection<CompanyCollaborationResponse> Items);

    private sealed record DecideCompanyCollaborationRequest(string Status, string? Reason);
}
