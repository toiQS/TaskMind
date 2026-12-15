using System.Net.Http;

namespace TaskMind.Apps.Services;

public sealed record StudentNominationResponse(
    Guid Id,
    Guid SchoolId,
    string SchoolName,
    Guid StudentId,
    string StudentName,
    string StudentCode,
    Guid? TeacherId,
    Guid? TargetCompanyId,
    string? TargetCompanyName,
    string TargetPosition,
    string Skills,
    string Achievement,
    string Source,
    string Status,
    string DecisionReason,
    bool StudentConsentConfirmed,
    DateTimeOffset CreatedAtUtc);

public sealed record NominationMemberResponse(
    Guid AccountId,
    Guid LinkedUserId,
    string FirstName,
    string LastName,
    string NickName,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? LeftAtUtc);

public sealed record NominationCompanyResponse(Guid Id, string Name);

public sealed record TeacherNominationCandidateResponse(
    Guid StudentId, string StudentName, string StudentCode);

public sealed record CreateStudentNominationApiRequest(
    Guid StudentId,
    Guid? TeacherId,
    Guid? TargetCompanyId,
    string Source,
    string TargetPosition,
    string Skills,
    string Achievement,
    bool StudentConsentConfirmed);

public interface ICompanyStudentNominationApiService
{
    Task<IReadOnlyList<StudentNominationResponse>> ListAsync(
        Guid companyId, CancellationToken cancellationToken = default);
    Task DecideAsync(
        Guid companyId,
        Guid nominationId,
        string status,
        string? reason,
        CancellationToken cancellationToken = default);
}

public interface ISchoolStudentNominationApiService : ICompanyStudentNominationApiService
{
    Task<IReadOnlyList<StudentNominationResponse>> ListSchoolAsync(
        Guid schoolId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NominationMemberResponse>> ListMembersAsync(
        Guid schoolId, string memberType, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NominationCompanyResponse>> ListCompaniesAsync(
        Guid schoolId, CancellationToken cancellationToken = default);
    Task<Guid> CreateAsync(
        Guid schoolId,
        CreateStudentNominationApiRequest request,
        CancellationToken cancellationToken = default);
    Task ForwardAsync(
        Guid schoolId,
        Guid nominationId,
        Guid companyId,
        CancellationToken cancellationToken = default);
}

public interface ITeacherStudentNominationApiService
{
    Task<IReadOnlyList<TeacherNominationCandidateResponse>> ListCandidatesAsync(
        Guid schoolId, Guid teacherId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentNominationResponse>> ListTeacherAsync(
        Guid schoolId, CancellationToken cancellationToken = default);
    Task<Guid> CreateAsync(
        Guid schoolId,
        CreateStudentNominationApiRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class StudentNominationApiService :
    ISchoolStudentNominationApiService,
    ITeacherStudentNominationApiService
{
    private readonly TaskMindApiClient _api;

    public static StudentNominationApiService Shared { get; } =
        new(TaskMindApiClient.Shared);

    public StudentNominationApiService(TaskMindApiClient api) =>
        _api = api ?? throw new ArgumentNullException(nameof(api));

    public async Task<IReadOnlyList<StudentNominationResponse>> ListAsync(
        Guid companyId, CancellationToken cancellationToken = default)
    {
        var result = await _api.SendAuthenticatedAsync<StudentNominationListResponse>(
            HttpMethod.Get,
            $"companies/{companyId}/student-nominations",
            cancellationToken: cancellationToken)
            ?? throw new TaskMindApiException("API không trả về danh sách đề cử học viên.");
        return result.Items.ToArray();
    }

    public async Task<IReadOnlyList<StudentNominationResponse>> ListSchoolAsync(
        Guid schoolId, CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<StudentNominationListResponse>(
            HttpMethod.Get,
            $"schools/{schoolId}/student-nominations",
            cancellationToken: cancellationToken)
            is { } result
            ? result.Items.ToArray()
            : throw new TaskMindApiException("API không trả về danh sách đề cử của trường.");

    public async Task<IReadOnlyList<StudentNominationResponse>> ListTeacherAsync(
        Guid schoolId, CancellationToken cancellationToken = default) =>
        await ListSchoolAsync(schoolId, cancellationToken);

    public async Task<IReadOnlyList<NominationMemberResponse>> ListMembersAsync(
        Guid schoolId, string memberType, CancellationToken cancellationToken = default)
    {
        var members = new List<NominationMemberResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _api.SendAuthenticatedAsync<MemberPageResponse>(
                HttpMethod.Get,
                $"schools/{schoolId}/{memberType}?status=Active&page={page}&pageSize=100",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException($"API không trả về danh sách {memberType}.");
            members.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (members.Count < totalCount);
        return members;
    }

    public async Task<IReadOnlyList<NominationCompanyResponse>> ListCompaniesAsync(
        Guid schoolId, CancellationToken cancellationToken = default)
    {
        var companies = new List<NominationCompanyResponse>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _api.SendAuthenticatedAsync<NominationCompanyPageResponse>(
                HttpMethod.Get,
                $"schools/{schoolId}/nomination-companies?page={page}&pageSize=100",
                cancellationToken: cancellationToken)
                ?? throw new TaskMindApiException("API không trả về danh sách doanh nghiệp.");
            companies.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (companies.Count < totalCount);
        return companies;
    }

    public async Task<IReadOnlyList<TeacherNominationCandidateResponse>> ListCandidatesAsync(
        Guid schoolId, Guid teacherId, CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<TeacherNominationCandidateListResponse>(
            HttpMethod.Get,
            $"schools/{schoolId}/teachers/{teacherId}/student-nomination-candidates",
            cancellationToken: cancellationToken)
            is { } result
            ? result.Items.ToArray()
            : throw new TaskMindApiException("API không trả về danh sách học viên được phân công.");

    public async Task<Guid> CreateAsync(
        Guid schoolId,
        CreateStudentNominationApiRequest request,
        CancellationToken cancellationToken = default)
    {
        var id = await _api.SendAuthenticatedAsync<Guid>(
            HttpMethod.Post,
            $"schools/{schoolId}/student-nominations",
            request,
            cancellationToken);
        return id == Guid.Empty
            ? throw new TaskMindApiException("API không xác nhận việc tạo đề cử.")
            : id;
    }

    public async Task ForwardAsync(
        Guid schoolId,
        Guid nominationId,
        Guid companyId,
        CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Post,
            $"schools/{schoolId}/student-nominations/{nominationId}/forward",
            new ForwardStudentNominationRequest(companyId),
            cancellationToken);

    public async Task DecideAsync(
        Guid companyId,
        Guid nominationId,
        string status,
        string? reason,
        CancellationToken cancellationToken = default) =>
        await _api.SendAuthenticatedAsync<object>(
            HttpMethod.Patch,
            $"companies/{companyId}/student-nominations/{nominationId}/decision",
            new DecideStudentNominationRequest(status, reason),
            cancellationToken);

    private sealed record StudentNominationListResponse(
        IReadOnlyCollection<StudentNominationResponse> Items);

    private sealed record MemberPageResponse(
        IReadOnlyCollection<NominationMemberResponse> Items,
        int Page,
        int PageSize,
        int TotalCount);

    private sealed record NominationCompanyPageResponse(
        IReadOnlyCollection<NominationCompanyResponse> Items,
        int Page,
        int PageSize,
        int TotalCount);

    private sealed record TeacherNominationCandidateListResponse(
        IReadOnlyCollection<TeacherNominationCandidateResponse> Items);

    private sealed record DecideStudentNominationRequest(string Status, string? Reason);
    private sealed record ForwardStudentNominationRequest(Guid CompanyId);
}
