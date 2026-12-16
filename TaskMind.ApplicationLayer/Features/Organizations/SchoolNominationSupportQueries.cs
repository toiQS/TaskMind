using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record NominationCompanyDto(Guid Id, string Name);

public sealed record NominationCompanyPageDto(
    IReadOnlyCollection<NominationCompanyDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record ListNominationCompaniesQuery(Guid SchoolId, int Page, int PageSize)
    : IRequest<ServiceResult<NominationCompanyPageDto>>;

public sealed class ListNominationCompaniesHandler
    : IRequestHandler<ListNominationCompaniesQuery, ServiceResult<NominationCompanyPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListNominationCompaniesHandler(
        IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<NominationCompanyPageDto>> Handle(
        ListNominationCompaniesQuery query, CancellationToken ct)
    {
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<NominationCompanyPageDto>.Failure("Page hoặc PageSize không hợp lệ.");

        var accountId = _session.GetUserId();
        var admin = !accountId.HasValue
            ? null
            : await _db.AdminSchools.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == accountId.Value, ct);
        if (admin is not { IsVerified: true, Status: EntityStatus.Active } ||
            admin.SchoolId != query.SchoolId ||
            !await _db.Schools.AnyAsync(item =>
                item.Id == query.SchoolId && item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<NominationCompanyPageDto>.Forbidden(
                "Chỉ Admin của cơ sở đào tạo mới có thể chọn doanh nghiệp nhận đề cử.");

        var companies = _db.Companies.AsNoTracking().Where(item =>
            item.IsVerified && item.Status == EntityStatus.Active);
        var total = await companies.CountAsync(ct);
        var items = await companies.OrderBy(item => item.CompanyName)
            .ThenBy(item => item.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(item => new NominationCompanyDto(item.Id, item.CompanyName))
            .ToArrayAsync(ct);
        return ServiceResult<NominationCompanyPageDto>.Success(
            new NominationCompanyPageDto(items, query.Page, query.PageSize, total));
    }
}

public sealed record TeacherNominationCandidateDto(
    Guid StudentId, string StudentName, string StudentCode);

public sealed record TeacherNominationCandidateListDto(
    IReadOnlyCollection<TeacherNominationCandidateDto> Items);

public sealed record ListTeacherNominationCandidatesQuery(Guid SchoolId, Guid TeacherId)
    : IRequest<ServiceResult<TeacherNominationCandidateListDto>>;

public sealed class ListTeacherNominationCandidatesHandler
    : IRequestHandler<ListTeacherNominationCandidatesQuery, ServiceResult<TeacherNominationCandidateListDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListTeacherNominationCandidatesHandler(
        IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<TeacherNominationCandidateListDto>> Handle(
        ListTeacherNominationCandidatesQuery query, CancellationToken ct)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value != query.TeacherId)
            return ServiceResult<TeacherNominationCandidateListDto>.Forbidden();

        var teacher = await _db.Teachers.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == query.TeacherId &&
            item.SchoolId == query.SchoolId &&
            item.IsVerified &&
            item.IsActive &&
            item.Status == EntityStatus.Active, ct);
        if (teacher is null ||
            !await _db.Schools.AnyAsync(item =>
                item.Id == query.SchoolId && item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<TeacherNominationCandidateListDto>.Forbidden();

        var studentIds = await _db.Courses.AsNoTracking()
            .Where(item => item.SchoolId == query.SchoolId && item.TeacherId == query.TeacherId)
            .SelectMany(item => item.Students.Select(student => student.StudentId))
            .Distinct()
            .ToArrayAsync(ct);
        var students = await _db.Students.AsNoTracking()
            .Where(item => studentIds.Contains(item.Id) &&
                item.SchoolId == query.SchoolId &&
                item.IsVerified &&
                item.IsActive &&
                item.Status == EntityStatus.Active)
            .OrderBy(item => item.Profile.LastName)
            .ThenBy(item => item.Profile.FirstName)
            .Select(item => new
            {
                item.Id,
                item.Profile.FirstName,
                item.Profile.LastName
            })
            .ToArrayAsync(ct);

        return ServiceResult<TeacherNominationCandidateListDto>.Success(
            new TeacherNominationCandidateListDto(students.Select(item =>
                new TeacherNominationCandidateDto(
                    item.Id,
                    $"{item.FirstName} {item.LastName}".Trim(),
                    item.Id.ToString("N")[..8])).ToArray()));
    }
}
