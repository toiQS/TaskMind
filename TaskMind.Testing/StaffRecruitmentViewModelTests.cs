using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
using TaskMind.Apps.ViewModels.Companies;
using TaskMind.Apps.ViewModels.Staffs;

namespace TaskMind.Testing;

[TestClass]
public sealed class StaffRecruitmentViewModelTests
{
    [TestMethod]
    public async Task Recruitment_UsesServerPermissionInsteadOfPreviewPosition()
    {
        var api = new FakeStaffRecruitmentApi(
            new RecruitmentAccessResponse(Guid.NewGuid(), false));
        var manager = new StaffUserContext(
            "Recruiter", "recruiter@example.com", "Manager",
            StaffPositionLevel.Manager, "Company");
        var viewModel = new StaffRecruitmentViewModel(manager, api);

        await viewModel.LoadAsync();

        Assert.IsFalse(viewModel.CanManageRecruitment);
        Assert.IsTrue(viewModel.IsAccessDenied);
        Assert.IsEmpty(viewModel.CandidateApplications);
        Assert.IsTrue(viewModel.AccessNotice.Contains("chưa được Admin", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task Recruitment_DoesNotChangeApplicationWhenApiRejectsTransition()
    {
        var applicationId = Guid.NewGuid();
        var api = new FakeStaffRecruitmentApi(
            new RecruitmentAccessResponse(Guid.NewGuid(), true),
            [
                new(applicationId, Guid.NewGuid(), Guid.NewGuid(), "Candidate",
                    "Engineer", "Submitted", DateTime.UtcNow)
            ],
            transitionException: new TaskMindApiException("Forbidden"));
        var viewModel = new StaffRecruitmentViewModel(api: api);

        await viewModel.LoadAsync();
        viewModel.MarkUnderReviewCommand.Execute(null);

        Assert.AreEqual("Submitted", viewModel.SelectedCandidateApplication!.Status);
        Assert.IsTrue(viewModel.StatusMessage.Contains("Forbidden", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task CompanyStaff_GrantRecruitmentPermissionPersistsAndUpdatesRecord()
    {
        var staff = new StaffResponse(
            Guid.NewGuid(), Guid.NewGuid(), "Mai", "Anh", "Mai Anh", true,
            DateTimeOffset.UtcNow, null, false);
        var api = new FakeCompanyStaffApi([staff]);
        var viewModel = new CompanyStaffViewModel(Guid.NewGuid(), api);
        await viewModel.LoadAsync();

        var grant = viewModel.AvailableActions.Single(action => action.Key == "RecruitmentPermission");
        viewModel.RequestActionCommand.Execute(grant);
        viewModel.ConfirmActionCommand.Execute(null);

        Assert.IsTrue(api.LastPermissionValue);
        Assert.IsTrue(viewModel.SelectedRecord!.Details.Any(detail =>
            detail.Label == "Quyền tuyển dụng" && detail.Value == "Đã cấp"));
    }

    private sealed class FakeStaffRecruitmentApi(
        RecruitmentAccessResponse access,
        IReadOnlyList<CompanyJobApplicationResponse>? applications = null,
        Exception? transitionException = null) : IStaffRecruitmentApiService
    {
        public Task<RecruitmentAccessResponse> GetMyRecruitmentAccessAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(access);

        public Task<IReadOnlyList<CompanyJobApplicationResponse>> ListApplicationsAsync(
            Guid companyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(applications ?? []);

        public Task TransitionApplicationAsync(
            Guid applicationId, string status, CancellationToken cancellationToken = default) =>
            transitionException is null
                ? Task.CompletedTask
                : Task.FromException(transitionException);

        public Task<Guid> InviteSuccessfulApplicantAsync(
            Guid applicationId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Guid.NewGuid());
    }

    private sealed class FakeCompanyStaffApi(IReadOnlyList<StaffResponse> staff)
        : ICompanyStaffApiService
    {
        public bool? LastPermissionValue { get; private set; }

        public Task<IReadOnlyList<StaffResponse>> ListStaffAsync(
            Guid companyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(staff);

        public Task SetRecruitmentPermissionAsync(
            Guid companyId,
            Guid staffId,
            bool canManageRecruitment,
            CancellationToken cancellationToken = default)
        {
            LastPermissionValue = canManageRecruitment;
            return Task.CompletedTask;
        }

        public Task DeactivateAsync(
            Guid companyId, Guid staffId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
