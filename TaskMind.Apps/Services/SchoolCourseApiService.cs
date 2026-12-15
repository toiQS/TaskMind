using System.Net.Http;

namespace TaskMind.Apps.Services;

public sealed record SchoolCourseResponse(
    Guid Id,
    string Name,
    Guid SchoolId,
    Guid TeacherId,
    string Status,
    IReadOnlyCollection<Guid> StudentIds,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record SchoolTeacherResponse(
    Guid AccountId,
    Guid LinkedUserId,
    string FirstName,
    string LastName,
    string NickName,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LeftAtUtc);

public sealed record SchoolCourseOfferingResponse(
    Guid Id,
    Guid CourseId,
    string CourseName,
    Guid SchoolId,
    Guid TeacherId,
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity,
    int EnrolledCount,
    bool IsRegistrationOpen);

public interface ISchoolCourseApiService
{
    Task<IReadOnlyList<SchoolCourseResponse>> ListCoursesAsync(
        Guid schoolId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SchoolTeacherResponse>> ListTeachersAsync(
        Guid schoolId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SchoolCourseOfferingResponse>> ListOfferingsAsync(
        Guid schoolId, CancellationToken cancellationToken = default);
    Task<Guid> CreateOfferingAsync(
        Guid schoolId,
        Guid courseId,
        Guid teacherId,
        string scheduleDays,
        string startTime,
        string endTime,
        string location,
        int capacity,
        CancellationToken cancellationToken = default);
    Task SetRegistrationAsync(
        Guid schoolId,
        Guid offeringId,
        bool isOpen,
        CancellationToken cancellationToken = default);
}

public sealed class SchoolCourseApiService : ISchoolCourseApiService
{
    private const int PageSize = 100;
    private readonly TaskMindApiClient _api;

    public static SchoolCourseApiService Shared { get; } =
        new(TaskMindApiClient.Shared);

    public SchoolCourseApiService(TaskMindApiClient api) =>
        _api = api ?? throw new ArgumentNullException(nameof(api));

    public async Task<IReadOnlyList<SchoolCourseResponse>> ListCoursesAsync(
        Guid schoolId, CancellationToken cancellationToken = default)
    {
        var courses = new List<SchoolCourseResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _api.SendAuthenticatedAsync<CoursePageResponse>(
                HttpMethod.Get,
                $"schools/{schoolId}/courses?page={page}&pageSize={PageSize}",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách môn học.");
            courses.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (courses.Count < totalCount);
        return courses;
    }

    public async Task<IReadOnlyList<SchoolTeacherResponse>> ListTeachersAsync(
        Guid schoolId, CancellationToken cancellationToken = default)
    {
        var teachers = new List<SchoolTeacherResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _api.SendAuthenticatedAsync<MemberPageResponse>(
                HttpMethod.Get,
                $"schools/{schoolId}/teachers?status=Active&page={page}&pageSize={PageSize}",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách giảng viên.");
            teachers.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (teachers.Count < totalCount);
        return teachers;
    }

    public async Task<IReadOnlyList<SchoolCourseOfferingResponse>> ListOfferingsAsync(
        Guid schoolId, CancellationToken cancellationToken = default)
    {
        var result = await _api.SendAuthenticatedAsync<CourseOfferingListResponse>(
            HttpMethod.Get,
            $"schools/{schoolId}/course-offerings",
            cancellationToken: cancellationToken)
            ?? throw new TaskMindApiException("API không trả về danh sách lịch học.");
        return result.Items.ToArray();
    }

    public async Task<Guid> CreateOfferingAsync(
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
        var id = await _api.SendAuthenticatedAsync<Guid>(
            HttpMethod.Post,
            $"schools/{schoolId}/course-offerings",
            new CourseOfferingRequest(
                courseId, teacherId, scheduleDays, startTime, endTime, location, capacity),
            cancellationToken);
        return id == Guid.Empty
            ? throw new TaskMindApiException("API không xác nhận việc tạo lịch học.")
            : id;
    }

    public async Task SetRegistrationAsync(
        Guid schoolId,
        Guid offeringId,
        bool isOpen,
        CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Patch,
            $"schools/{schoolId}/course-offerings/{offeringId}/registration",
            new SetRegistrationRequest(isOpen),
            cancellationToken);

    private sealed record CoursePageResponse(
        IReadOnlyCollection<SchoolCourseResponse> Items,
        int Page,
        int PageSize,
        int TotalCount);

    private sealed record MemberPageResponse(
        IReadOnlyCollection<SchoolTeacherResponse> Items,
        int Page,
        int PageSize,
        int TotalCount);

    private sealed record CourseOfferingListResponse(
        IReadOnlyCollection<SchoolCourseOfferingResponse> Items);

    private sealed record CourseOfferingRequest(
        Guid CourseId,
        Guid TeacherId,
        string ScheduleDays,
        string StartTime,
        string EndTime,
        string Location,
        int Capacity);

    private sealed record SetRegistrationRequest(bool IsOpen);
}
