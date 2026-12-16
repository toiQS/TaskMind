using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Carries the fields required to create a student nomination.</summary>
public sealed record CreateStudentNominationRequest(
    Guid StudentId,
    Guid? TeacherId,
    Guid? TargetCompanyId,
    string Source,
    string TargetPosition,
    string Skills,
    string Achievement,
    bool StudentConsentConfirmed);

/// <summary>Carries the fields required to forward student nomination.</summary>
public sealed record ForwardStudentNominationRequest(Guid CompanyId);

/// <summary>Carries the fields required to decide student nomination.</summary>
public sealed record DecideStudentNominationRequest(string Status, string? Reason);

/// <summary>Carries student nomination data returned by application operations.</summary>
public sealed record StudentNominationDto(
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

/// <summary>Represents a collection of student nomination records.</summary>
public sealed record StudentNominationListDto(IReadOnlyCollection<StudentNominationDto> Items);

/// <summary>Carries the fields required to create a company collaboration.</summary>
public sealed record CreateCompanyCollaborationRequest(
    Guid? ProjectId,
    string Type,
    string Title,
    string Description);

/// <summary>Carries the fields required to decide company collaboration.</summary>
public sealed record DecideCompanyCollaborationRequest(string Status, string? Reason = null);

/// <summary>Carries company collaboration request data returned by application operations.</summary>
public sealed record CompanyCollaborationRequestDto(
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

/// <summary>Represents a collection of company collaboration request records.</summary>
public sealed record CompanyCollaborationRequestListDto(
    IReadOnlyCollection<CompanyCollaborationRequestDto> Items);

/// <summary>Handles student nomination workflows.</summary>
public sealed partial class StudentNominationHandlers
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public StudentNominationHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }











    private async Task<ServiceResult<StudentNominationListDto>> ToNominationList(
        IReadOnlyCollection<StudentNomination> nominations,
        CancellationToken ct)
    {
        var studentIds = nominations.Select(item => item.StudentId).Distinct().ToArray();
        var schoolIds = nominations.Select(item => item.SchoolId).Distinct().ToArray();
        var companyIds = nominations.Where(item => item.TargetCompanyId.HasValue)
            .Select(item => item.TargetCompanyId!.Value).Distinct().ToArray();
        var students = await _db.Students.AsNoTracking().Include(item => item.Profile)
            .Where(item => studentIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, ct);
        var schools = await _db.Schools.AsNoTracking().Where(item => schoolIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var companies = await _db.Companies.AsNoTracking().Where(item => companyIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var dto = nominations.Select(item => new StudentNominationDto(
            item.Id,
            item.SchoolId,
            schools.TryGetValue(item.SchoolId, out var school) ? school.SchoolName : string.Empty,
            item.StudentId,
            students.TryGetValue(item.StudentId, out var student)
                ? $"{student.Profile.FirstName} {student.Profile.LastName}".Trim()
                : string.Empty,
            item.StudentId.ToString("N")[..8],
            item.TeacherId,
            item.TargetCompanyId,
            item.TargetCompanyId.HasValue && companies.TryGetValue(item.TargetCompanyId.Value, out var company)
                ? company.CompanyName
                : null,
            item.TargetPosition,
            item.Skills,
            item.Achievement,
            item.Source.ToString(),
            item.WorkflowStatus.ToString(),
            item.DecisionReason,
            item.StudentConsentConfirmed,
            item.CreatedAtUtc)).ToArray();
        return ServiceResult<StudentNominationListDto>.Success(new StudentNominationListDto(dto));
    }

    private async Task<Account?> CurrentAccount(CancellationToken ct)
    {
        var id = _session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    private async Task<bool> CanManageSchool(Account? account, Guid schoolId, CancellationToken ct) =>
        account switch
        {
            AdminSchool admin => admin.SchoolId == schoolId &&
                                 await _db.Schools.AnyAsync(item =>
                                     item.Id == schoolId && item.IsVerified &&
                                     item.Status == EntityStatus.Active, ct),
            Teacher teacher => teacher.IsActive && teacher.SchoolId == schoolId,
            _ => false
        };
}

/// <summary>Handles company collaboration request workflows.</summary>
public sealed partial class CompanyCollaborationRequestHandlers
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CompanyCollaborationRequestHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }







    private async Task<Account?> CurrentAccount(CancellationToken ct)
    {
        var id = _session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }
}
