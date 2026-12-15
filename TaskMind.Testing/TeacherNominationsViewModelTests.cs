using TaskMind.Apps.Services;
using TaskMind.Apps.ViewModels.Teachers;

namespace TaskMind.Testing;

[TestClass]
public sealed class TeacherNominationsViewModelTests
{
    [TestMethod]
    public async Task Nominations_LoadsAssignedStudentsAndSubmitsWithConsentThroughApi()
    {
        var teacherId = Guid.NewGuid();
        var schoolId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var nominationId = Guid.NewGuid();
        var api = new FakeTeacherNominationApi(
            [new(studentId, "Nguyễn An", "a1b2c3d4")],
            nominationId);
        var viewModel = new TeacherNominationsViewModel(teacherId, schoolId, api);

        await viewModel.InitializeAsync();
        viewModel.TargetPosition = "Backend Developer";
        viewModel.Skills = "C#";
        viewModel.Achievement = "Hoàn thành dự án";
        viewModel.StudentConsentConfirmed = true;

        viewModel.SubmitNominationCommand.Execute(null);
        await api.CreateCalled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        api.CreateResult.SetResult(nominationId);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!viewModel.SubmitNominationCommand.CanExecute(null))
            await Task.Delay(1, timeout.Token);

        Assert.AreEqual(studentId, viewModel.EligibleStudents.Single().Id);
        Assert.AreEqual(schoolId, api.CreatedSchoolId);
        Assert.AreEqual(studentId, api.CreatedRequest!.StudentId);
        Assert.AreEqual(teacherId, api.CreatedRequest.TeacherId);
        Assert.IsNull(api.CreatedRequest.TargetCompanyId);
        Assert.AreEqual("Teacher", api.CreatedRequest.Source);
        Assert.IsTrue(api.CreatedRequest.StudentConsentConfirmed);
        Assert.AreEqual(nominationId, viewModel.SelectedNomination!.Id);
        Assert.IsFalse(viewModel.StudentConsentConfirmed);
    }

    [TestMethod]
    public async Task Nominations_PreservesConsentAndDoesNotAddNominationWhenApiRejects()
    {
        var api = new FakeTeacherNominationApi(
            [new(Guid.NewGuid(), "Nguyễn An", "a1b2c3d4")],
            Guid.NewGuid());
        var viewModel = new TeacherNominationsViewModel(Guid.NewGuid(), Guid.NewGuid(), api);
        await viewModel.InitializeAsync();
        viewModel.TargetPosition = "Backend Developer";
        viewModel.Skills = "C#";
        viewModel.Achievement = "Hoàn thành dự án";
        viewModel.StudentConsentConfirmed = true;

        viewModel.SubmitNominationCommand.Execute(null);
        await api.CreateCalled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        api.CreateResult.SetException(new TaskMindApiException("Forbidden"));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!viewModel.SubmitNominationCommand.CanExecute(null))
            await Task.Delay(1, timeout.Token);

        Assert.IsEmpty(viewModel.Nominations);
        Assert.IsTrue(viewModel.StudentConsentConfirmed);
        Assert.IsTrue(viewModel.StatusMessage.Contains("Forbidden", StringComparison.Ordinal));
    }

    private sealed class FakeTeacherNominationApi(
        IReadOnlyList<TeacherNominationCandidateResponse> candidates,
        Guid createdNominationId) : ITeacherStudentNominationApiService
    {
        public Guid? CreatedSchoolId { get; private set; }
        public CreateStudentNominationApiRequest? CreatedRequest { get; private set; }
        public TaskCompletionSource CreateCalled { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<Guid> CreateResult { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<IReadOnlyList<TeacherNominationCandidateResponse>> ListCandidatesAsync(
            Guid schoolId, Guid teacherId, CancellationToken cancellationToken = default) =>
            Task.FromResult(candidates);

        public Task<IReadOnlyList<StudentNominationResponse>> ListTeacherAsync(
            Guid schoolId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<StudentNominationResponse> result = CreatedRequest is null
                ? []
                : [
                    new StudentNominationResponse(
                        createdNominationId,
                        schoolId,
                        "Example School",
                        CreatedRequest.StudentId,
                        "Nguyễn An",
                        "a1b2c3d4",
                        CreatedRequest.TeacherId,
                        null,
                        null,
                        CreatedRequest.TargetPosition,
                        CreatedRequest.Skills,
                        CreatedRequest.Achievement,
                        "Teacher",
                        "AwaitingSchoolReview",
                        string.Empty,
                        CreatedRequest.StudentConsentConfirmed,
                        DateTimeOffset.UtcNow)
                ];
            return Task.FromResult(result);
        }

        public Task<Guid> CreateAsync(
            Guid schoolId,
            CreateStudentNominationApiRequest request,
            CancellationToken cancellationToken = default)
        {
            CreatedSchoolId = schoolId;
            CreatedRequest = request;
            CreateCalled.TrySetResult();
            return CreateResult.Task;
        }
    }
}
