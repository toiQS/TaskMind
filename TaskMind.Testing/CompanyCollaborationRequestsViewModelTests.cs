using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Testing;

[TestClass]
public sealed class CompanyCollaborationRequestsViewModelTests
{
    [TestMethod]
    public async Task CollaborationRequests_LoadAndAcceptUseServerData()
    {
        var companyId = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        var api = new FakeCompanyCollaborationApi(
            [
                new(
                    requestId,
                    Guid.NewGuid(),
                    "Sender Company",
                    companyId,
                    null,
                    "ExternalRequest",
                    "Collaboration",
                    "Discuss a project",
                    "Pending",
                    string.Empty,
                    DateTimeOffset.UtcNow)
            ]);
        var viewModel = new CompanyCollaborationRequestsViewModel(companyId, api: api);

        await viewModel.InitializeAsync();
        viewModel.AcceptRequestCommand.Execute(viewModel.SelectedRequest);

        Assert.AreEqual(requestId, api.DecidedRequestId);
        Assert.AreEqual("Accepted", api.DecisionStatus);
        Assert.AreEqual(CompanyCollaborationRequestStatus.Accepted, viewModel.SelectedRequest?.Status);
        Assert.AreEqual(0, viewModel.PendingRequestCount);
    }

    [TestMethod]
    public async Task CollaborationRequests_DoesNotApplyDecisionWhenApiFails()
    {
        var api = new FakeCompanyCollaborationApi(
            [
                new(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Sender Company",
                    Guid.NewGuid(),
                    null,
                    "ProjectInvitation",
                    "Invitation",
                    "Join project",
                    "Pending",
                    string.Empty,
                    DateTimeOffset.UtcNow)
            ],
            new TaskMindApiException("Forbidden"));
        var viewModel = new CompanyCollaborationRequestsViewModel(Guid.NewGuid(), api: api);
        await viewModel.InitializeAsync();

        viewModel.RejectRequestCommand.Execute(viewModel.SelectedRequest);

        Assert.AreEqual(CompanyCollaborationRequestStatus.Pending, viewModel.SelectedRequest?.Status);
        Assert.IsTrue(viewModel.StatusMessage.Contains("Forbidden", StringComparison.Ordinal));
    }

    private sealed class FakeCompanyCollaborationApi(
        IReadOnlyList<CompanyCollaborationApiService.CompanyCollaborationResponse> requests,
        Exception? decisionException = null) : ICompanyCollaborationApi
    {
        public Guid? DecidedRequestId { get; private set; }
        public string? DecisionStatus { get; private set; }

        public Task<IReadOnlyList<CompanyCollaborationApiService.CompanyCollaborationResponse>> ListIncomingAsync(
            Guid companyId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(requests);

        public Task DecideAsync(
            Guid companyId,
            Guid requestId,
            string status,
            string? reason = null,
            CancellationToken cancellationToken = default)
        {
            DecidedRequestId = requestId;
            DecisionStatus = status;
            return decisionException is null
                ? Task.CompletedTask
                : Task.FromException(decisionException);
        }
    }
}
