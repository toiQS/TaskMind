using System.Net.Http;
using TaskMind.Apps.Services;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Testing;

[TestClass]
public sealed class CompanyRecruitmentViewModelTests
{
    [TestMethod]
    public async Task Recruitment_LoadsServerPostingsAndPersistsStatusAndCreation()
    {
        var companyId = Guid.NewGuid();
        var postingId = Guid.NewGuid();
        var createdId = Guid.NewGuid();
        var api = new FakeRecruitmentApi(
            [
                new(postingId, companyId, "Example Co", "Engineer", [], "Open", DateTime.UtcNow)
            ],
            createdId);
        var viewModel = new CompanyRecruitmentViewModel(companyId, api);

        await viewModel.InitializeAsync();

        Assert.AreEqual("Đang mở", viewModel.Records[0].Status);
        Assert.AreEqual(postingId, viewModel.SelectedRecord!.Id);
        Assert.IsTrue(viewModel.DataNotice.Contains("DỮ LIỆU TỪ API", StringComparison.Ordinal));

        viewModel.RequestActionCommand.Execute(viewModel.AvailableActions.Single(action => action.Key == "Close"));
        viewModel.ConfirmActionCommand.Execute(null);

        Assert.AreEqual(postingId, api.ClosedPostingId);
        Assert.AreEqual("Đã đóng", viewModel.SelectedRecord!.Status);

        viewModel.CreateNewCommand.Execute(null);
        viewModel.NewRecordTitle = "Designer";
        viewModel.ConfirmCreateCommand.Execute(null);

        Assert.AreEqual(companyId, api.CreatedCompanyId);
        Assert.AreEqual("Designer", api.CreatedTitle);
        Assert.AreEqual(createdId, viewModel.SelectedRecord!.Id);
        Assert.AreEqual("Bản nháp", viewModel.SelectedRecord!.Status);
    }

    [TestMethod]
    public async Task Recruitment_DoesNotChangePostingWhenServerRejectsAction()
    {
        var postingId = Guid.NewGuid();
        var api = new FakeRecruitmentApi(
            [new(postingId, Guid.NewGuid(), "Example Co", "Engineer", [], "Open", DateTime.UtcNow)],
            closeException: new TaskMindApiException("Forbidden"));
        var viewModel = new CompanyRecruitmentViewModel(Guid.NewGuid(), api);
        await viewModel.InitializeAsync();

        viewModel.RequestActionCommand.Execute(viewModel.AvailableActions.Single(action => action.Key == "Close"));
        viewModel.ConfirmActionCommand.Execute(null);

        Assert.AreEqual("Đang mở", viewModel.SelectedRecord!.Status);
        Assert.IsTrue(viewModel.IsActionDialogOpen);
        Assert.IsTrue(viewModel.DialogMessage.Contains("Forbidden", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Recruitment_CreatingFirstPostingRemovesEmptyStateRow()
    {
        var createdId = Guid.NewGuid();
        var viewModel = new CompanyRecruitmentViewModel(
            Guid.NewGuid(),
            new FakeRecruitmentApi([], createdId));
        await viewModel.InitializeAsync();
        viewModel.CreateNewCommand.Execute(null);
        viewModel.NewRecordTitle = "First posting";

        viewModel.ConfirmCreateCommand.Execute(null);

        Assert.HasCount(1, viewModel.Records);
        Assert.AreEqual(createdId, viewModel.Records[0].Id);
    }

    [TestMethod]
    public void Management_AllowsSelectionToBeClearedWhileRecordsAreReloaded()
    {
        var viewModel = new CompanyRecruitmentViewModel(
            Guid.NewGuid(),
            new FakeRecruitmentApi([]));

        viewModel.SelectedRecord = null;

        Assert.IsNull(viewModel.SelectedRecord);
        Assert.IsEmpty(viewModel.AvailableActions);
        Assert.IsFalse(viewModel.HasElectronicContract);
    }

    private sealed class FakeRecruitmentApi(
        IReadOnlyList<RecruitmentApiService.JobPostingResponse> postings,
        Guid createdId = default,
        Exception? closeException = null) : IRecruitmentApiService
    {
        public Guid? CreatedCompanyId { get; private set; }
        public string? CreatedTitle { get; private set; }
        public Guid? ClosedPostingId { get; private set; }

        public Task<IReadOnlyList<RecruitmentApiService.JobPostingResponse>> ListCompanyJobPostingsAsync(
            Guid companyId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(postings);

        public Task<Guid> CreateJobPostingAsync(
            Guid companyId,
            string title,
            IReadOnlyCollection<Guid> requiredSkillIds,
            CancellationToken cancellationToken = default)
        {
            CreatedCompanyId = companyId;
            CreatedTitle = title;
            return Task.FromResult(createdId);
        }

        public Task PublishAsync(Guid postingId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task CloseAsync(Guid postingId, CancellationToken cancellationToken = default)
        {
            if (closeException is not null)
                return Task.FromException(closeException);
            ClosedPostingId = postingId;
            return Task.CompletedTask;
        }

        public Task CancelAsync(
            Guid postingId,
            string? reason,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
