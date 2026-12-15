using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Testing;

[TestClass]
public sealed class CompanyNominationsViewModelTests
{
    [TestMethod]
    public async Task Nominations_LoadFromApiAndPersistDecisionBeforeUpdatingUi()
    {
        var nominationId = Guid.NewGuid();
        var api = new FakeNominationApi(
        [
            new(
                nominationId,
                Guid.NewGuid(),
                "Example School",
                Guid.NewGuid(),
                "Candidate",
                "a1b2c3d4",
                null,
                Guid.NewGuid(),
                "Example Company",
                "Engineer",
                "C#",
                "Project work",
                "Teacher",
                "Pending",
                string.Empty,
                true,
                DateTimeOffset.UtcNow)
        ]);
        var viewModel = new CompanyNominationsViewModel(Guid.NewGuid(), api);

        await viewModel.InitializeAsync();
        viewModel.OpenDecisionCommand.Execute("InterviewInvited");
        viewModel.ConfirmDecisionCommand.Execute(null);

        Assert.AreEqual(nominationId, api.DecidedNominationId);
        Assert.AreEqual("InterviewInvited", api.DecidedStatus);
        Assert.AreEqual(CompanyStudentNominationStatus.InterviewInvited,
            viewModel.SelectedNomination!.Status);
    }

    [TestMethod]
    public async Task Nominations_KeepsPendingStatusWhenApiRejectsDecision()
    {
        var api = new FakeNominationApi(
        [
            new(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Example School",
                Guid.NewGuid(),
                "Candidate",
                "a1b2c3d4",
                null,
                Guid.NewGuid(),
                "Example Company",
                "Engineer",
                "C#",
                "Project work",
                "Teacher",
                "Pending",
                string.Empty,
                true,
                DateTimeOffset.UtcNow)
        ],
        new TaskMindApiException("Forbidden"));
        var viewModel = new CompanyNominationsViewModel(Guid.NewGuid(), api);
        await viewModel.InitializeAsync();
        viewModel.OpenDecisionCommand.Execute("InterviewInvited");

        viewModel.ConfirmDecisionCommand.Execute(null);

        Assert.AreEqual(CompanyStudentNominationStatus.Pending,
            viewModel.SelectedNomination!.Status);
        Assert.IsTrue(viewModel.DialogMessage.Contains("Forbidden", StringComparison.Ordinal));
    }

    private sealed class FakeNominationApi(
        IReadOnlyList<StudentNominationResponse> items,
        Exception? decisionException = null) : ICompanyStudentNominationApiService
    {
        public Guid? DecidedNominationId { get; private set; }
        public string? DecidedStatus { get; private set; }

        public Task<IReadOnlyList<StudentNominationResponse>> ListAsync(
            Guid companyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(items);

        public Task DecideAsync(
            Guid companyId,
            Guid nominationId,
            string status,
            string? reason,
            CancellationToken cancellationToken = default)
        {
            if (decisionException is not null)
                return Task.FromException(decisionException);
            DecidedNominationId = nominationId;
            DecidedStatus = status;
            return Task.CompletedTask;
        }
    }
}
