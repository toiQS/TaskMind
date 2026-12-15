using TaskMind.Apps.Services;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Testing;

[TestClass]
public sealed class SchoolCourseScheduleViewModelTests
{
    [TestMethod]
    public async Task Schedule_LoadsPersistedCoursesTeachersAndOfferings()
    {
        var courseId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var api = new FakeSchoolCourseApi(
            [new(courseId, "C# cơ bản", Guid.NewGuid(), teacherId, "Active", [], DateTime.UtcNow, DateTime.UtcNow)],
            [new(teacherId, Guid.NewGuid(), "Nguyễn", "An", "Nguyễn An", true, DateTimeOffset.UtcNow, null)],
            [new(Guid.NewGuid(), courseId, "C# cơ bản", Guid.NewGuid(), teacherId,
                "Monday, Wednesday", "08:00", "09:30", "A101", 30, 5, true)]);
        var viewModel = new SchoolScheduleViewModel(Guid.NewGuid(), api);

        await viewModel.InitializeAsync();

        Assert.AreEqual(courseId, viewModel.Subjects.Single().Id);
        Assert.AreEqual("Nguyễn An", viewModel.Offerings.Single().TeacherName);
        Assert.AreEqual("Thứ 2, Thứ 4", viewModel.Offerings.Single().ScheduleDays);
        Assert.IsTrue(viewModel.Offerings.Single().IsRegistrationOpen);
    }

    [TestMethod]
    public async Task Schedule_CreatesAndChangesRegistrationOnlyThroughApi()
    {
        var courseId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var api = new FakeSchoolCourseApi(
            [new(courseId, "C# cơ bản", Guid.NewGuid(), teacherId, "Active", [], DateTime.UtcNow, DateTime.UtcNow)],
            [new(teacherId, Guid.NewGuid(), "Nguyễn", "An", "Nguyễn An", true, DateTimeOffset.UtcNow, null)],
            [],
            offeringId);
        var viewModel = new SchoolScheduleViewModel(Guid.NewGuid(), api);
        await viewModel.InitializeAsync();
        viewModel.ScheduleDays = "Thứ 2, Thứ 4";
        viewModel.StartTime = "08:00";
        viewModel.EndTime = "09:30";
        viewModel.Location = "A101";
        viewModel.Capacity = "30";

        viewModel.AddOfferingCommand.Execute(null);

        Assert.AreEqual("Monday, Wednesday", api.CreatedScheduleDays);
        Assert.AreEqual(offeringId, viewModel.SelectedOffering!.Id);
        viewModel.ToggleRegistrationCommand.Execute(null);
        Assert.IsTrue(api.LastRegistrationState);
        Assert.IsTrue(viewModel.SelectedOffering.IsRegistrationOpen);
    }

    private sealed class FakeSchoolCourseApi(
        IReadOnlyList<SchoolCourseResponse> courses,
        IReadOnlyList<SchoolTeacherResponse> teachers,
        IReadOnlyList<SchoolCourseOfferingResponse> offerings,
        Guid createdOfferingId = default) : ISchoolCourseApiService
    {
        public string? CreatedScheduleDays { get; private set; }
        public bool? LastRegistrationState { get; private set; }

        public Task<IReadOnlyList<SchoolCourseResponse>> ListCoursesAsync(
            Guid schoolId, CancellationToken cancellationToken = default) =>
            Task.FromResult(courses);

        public Task<IReadOnlyList<SchoolTeacherResponse>> ListTeachersAsync(
            Guid schoolId, CancellationToken cancellationToken = default) =>
            Task.FromResult(teachers);

        public Task<IReadOnlyList<SchoolCourseOfferingResponse>> ListOfferingsAsync(
            Guid schoolId, CancellationToken cancellationToken = default) =>
            Task.FromResult(offerings);

        public Task<Guid> CreateOfferingAsync(
            Guid schoolId,
            Guid courseId,
            Guid teacherId,
            string scheduleDays,
            string startTime,
            string endTime,
            string location,
            int capacity,
            CancellationToken cancellationToken = default)
        {
            CreatedScheduleDays = scheduleDays;
            return Task.FromResult(createdOfferingId);
        }

        public Task SetRegistrationAsync(
            Guid schoolId,
            Guid offeringId,
            bool isOpen,
            CancellationToken cancellationToken = default)
        {
            LastRegistrationState = isOpen;
            return Task.CompletedTask;
        }
    }
}
