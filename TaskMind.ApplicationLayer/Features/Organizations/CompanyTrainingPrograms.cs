using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Common;
using TaskMind.ApplicationLayer.Models.Organizations;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListCompanyTrainingProgramsQuery(
    Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<CompanyTrainingProgramResponse>>>;

public sealed record GetCompanyTrainingProgramQuery(Guid CompanyId, Guid ProgramId)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record SubmitCompanyTrainingProgramCommand(
    Guid CompanyId, SubmitCompanyTrainingProgramRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record ApproveCompanyTrainingProgramCommand(Guid CompanyId, Guid ProgramId)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record RejectCompanyTrainingProgramCommand(
    Guid CompanyId, Guid ProgramId, RejectCompanyTrainingProgramRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record AssignCompanyTrainingProgramCommand(
    Guid CompanyId, Guid ProgramId, AssignCompanyTrainingProgramRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record UpdateCompanyTrainingTaskCommand(
    Guid CompanyId, Guid ProgramId, Guid TaskId, UpdateCompanyTrainingTaskRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed partial class CompanyTrainingProgramHandlers :
    IRequestHandler<ListCompanyTrainingProgramsQuery, ServiceResult<PageResult<CompanyTrainingProgramResponse>>>,
    IRequestHandler<GetCompanyTrainingProgramQuery, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<SubmitCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<ApproveCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<RejectCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<AssignCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<UpdateCompanyTrainingTaskCommand, ServiceResult<CompanyTrainingProgramResponse>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CompanyTrainingProgramHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<PageResult<CompanyTrainingProgramResponse>>> Handle(
        ListCompanyTrainingProgramsQuery query, CancellationToken ct)
    {
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Failure(
                "Page phải từ 1 trở lên và PageSize phải từ 1 đến 100.");

        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (!await IsActiveCompany(query.CompanyId, ct) || !CanAccessCompanyTraining(account, query.CompanyId))
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Forbidden();

        CompanyTrainingProgramStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<CompanyTrainingProgramStatus>(query.Status, true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
                return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Failure(
                    "Trạng thái chương trình đào tạo không hợp lệ.");
            status = parsedStatus;
        }

        var programs = _db.CompanyTrainingPrograms.AsNoTracking()
            .Where(item => item.CompanyId == query.CompanyId);
        if (status.HasValue)
            programs = programs.Where(item => item.WorkflowStatus == status.Value);
        if (account is Staff staff && staff.DepartmentRole != StaffDepartmentRole.Trainer)
            programs = programs.Where(item => item.AssignedStaffId == staff.Id);

        var total = await programs.CountAsync(ct);
        var items = await IncludeResponseData(programs
                .OrderBy(item => item.WorkflowStatus == CompanyTrainingProgramStatus.PendingReview ? 0 : 1)
                .ThenByDescending(item => item.SubmittedAtUtc)
                .Skip(skip)
                .Take(query.PageSize))
            .ToArrayAsync(ct);

        return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Success(
            new PageResult<CompanyTrainingProgramResponse>(
                items.Select(ToResponse).ToArray(), query.Page, query.PageSize, total));
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        GetCompanyTrainingProgramQuery query, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (!CanAccessCompanyTraining(account, query.CompanyId) ||
            !await IsActiveCompany(query.CompanyId, ct))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await IncludeResponseData(_db.CompanyTrainingPrograms.AsNoTracking())
            .SingleOrDefaultAsync(item =>
                item.Id == query.ProgramId && item.CompanyId == query.CompanyId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");
        if (account is Staff staff &&
            staff.DepartmentRole != StaffDepartmentRole.Trainer &&
            program.AssignedStaffId != staff.Id)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        return ServiceResult<CompanyTrainingProgramResponse>.Success(ToResponse(program));
    }

    private async Task<ServiceResult<CompanyTrainingProgramResponse>> SaveDecision(
        CompanyTrainingProgram program, Guid actorId, string action, CancellationToken ct)
    {
        var audit = AuditLog.Record(actorId, action, nameof(CompanyTrainingProgram), program.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Error(audit.Message);

        _db.AuditLogs.Add(audit.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (OrganizationRules.IsUniqueViolation(
                   exception, "IX_CompanyTrainingPrograms_CompanyId_SequenceNumber"))
        {
            return ServiceResult<CompanyTrainingProgramResponse>.Conflict(
                "Một chương trình khác vừa được duyệt. Hãy tải lại danh sách rồi thử lại.");
        }

        var responseProgram = await IncludeResponseData(_db.CompanyTrainingPrograms.AsNoTracking())
            .SingleAsync(item => item.Id == program.Id, ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(ToResponse(responseProgram));
    }

    private async Task<CompanyTrainingProgram?> LoadTrackedProgram(
        Guid companyId, Guid programId, CancellationToken ct) =>
        await _db.CompanyTrainingPrograms.SingleOrDefaultAsync(
            item => item.Id == programId && item.CompanyId == companyId, ct);

    private async Task<AdminCompany?> GetCompanyAdmin(Guid companyId, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is not AdminCompany admin ||
            !admin.IsVerified ||
            admin.Status != EntityStatus.Active ||
            admin.CompanyId != companyId ||
            !await IsActiveCompany(companyId, ct))
            return null;
        return admin;
    }

    private async Task<Staff?> GetActiveTrainer(Guid companyId, CancellationToken ct)
    {
        var accountId = _session.GetUserId();
        if (accountId is null || accountId == Guid.Empty ||
            !await IsActiveCompany(companyId, ct))
            return null;
        var staff = await _db.Staffs
            .SingleOrDefaultAsync(item =>
                item.Id == accountId && item.CompanyId == companyId, ct);
        return staff is
        {
            IsVerified: true,
            Status: EntityStatus.Active,
            IsActive: true,
            DepartmentRole: StaffDepartmentRole.Trainer
        }
            ? staff
            : null;
    }

    private async Task<bool> IsActiveCompany(Guid companyId, CancellationToken ct) =>
        await _db.Companies.AnyAsync(item =>
            item.Id == companyId &&
            item.IsVerified &&
            item.Status == EntityStatus.Active, ct);

    private static bool CanAccessCompanyTraining(Account? account, Guid companyId) =>
        account switch
        {
            AdminCompany admin =>
                admin.IsVerified && admin.Status == EntityStatus.Active && admin.CompanyId == companyId,
            Staff staff =>
                staff.IsVerified && staff.Status == EntityStatus.Active &&
                staff.IsActive && staff.CompanyId == companyId,
            _ => false
        };

    private static IQueryable<CompanyTrainingProgram> IncludeResponseData(
        IQueryable<CompanyTrainingProgram> programs) =>
        programs
            .Include(item => item.CreatedByStaff)
            .Include(item => item.ReviewedByAdmin)
            .Include(item => item.AssignedStaff)
            .Include(item => item.Tasks).ThenInclude(item => item.Project);

    private static CompanyTrainingProgramResponse ToResponse(CompanyTrainingProgram program) =>
        new(
            program.Id,
            program.CompanyId,
            program.Title,
            program.Topic,
            program.Requirements,
            program.WorkflowStatus.ToString(),
            program.SequenceNumber,
            GetDisplayName(program.CreatedByStaff.Profile),
            program.SubmittedAtUtc,
            program.ReviewNote,
            program.ReviewedByAdmin is null
                ? null
                : GetDisplayName(program.ReviewedByAdmin.Profile),
            program.ReviewedAtUtc,
            program.AssignedStaffId,
            program.AssignedStaff is null
                ? null
                : GetDisplayName(program.AssignedStaff.Profile),
            program.AssignedAtUtc,
            program.CompletedTaskCount,
            program.ProgressPercent,
            program.IsComplete,
            program.Tasks.Select(task => new CompanyTrainingTaskResponse(
                task.Id,
                task.ProjectId,
                task.Project.Title,
                task.Requirement,
                task.IsCompleted,
                task.CompletedAtUtc)).ToArray());

    private static string GetDisplayName(Profile profile)
    {
        var fullName = $"{profile.FirstName} {profile.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? profile.NickName : fullName;
    }
}
