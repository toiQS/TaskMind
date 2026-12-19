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

public sealed class CompanyTrainingProgramHandlers :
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

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        SubmitCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var trainer = await GetActiveTrainer(command.CompanyId, ct);
        if (trainer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden(
                "Chỉ nhân sự đào tạo đang hoạt động của công ty mới có thể gửi chương trình.");
        if (!await IsActiveCompany(command.CompanyId, ct))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden(
                "Công ty không ở trạng thái hoạt động.");

        var projectIds = command.Request.Tasks.Select(task => task.ProjectId).Distinct().ToArray();
        var projects = await _db.Projects
            .Where(item => projectIds.Contains(item.Id) && item.OwningEntityId == command.CompanyId)
            .ToDictionaryAsync(item => item.Id, ct);
        if (projects.Count != projectIds.Length)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(
                "Một hoặc nhiều dự án không thuộc công ty hoặc không tồn tại.");

        var inputs = command.Request.Tasks
            .Select(task => new CompanyTrainingTaskInput(projects[task.ProjectId], task.Requirement))
            .ToArray();
        var submitted = CompanyTrainingProgram.Submit(
            await _db.Companies.SingleAsync(item => item.Id == command.CompanyId, ct),
            trainer,
            command.Request.Title,
            command.Request.Topic,
            command.Request.Requirements,
            inputs);
        if (!submitted.IsSuccess || submitted.Data is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(submitted.Message);

        var audit = AuditLog.Record(
            trainer.Id, "CompanyTrainingProgramSubmitted",
            nameof(CompanyTrainingProgram), submitted.Data.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Error(audit.Message);

        _db.CompanyTrainingPrograms.Add(submitted.Data);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(ToResponse(submitted.Data));
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        ApproveCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var reviewer = await GetCompanyAdmin(command.CompanyId, ct);
        if (reviewer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");

        var maxSequence = await _db.CompanyTrainingPrograms
            .Where(item => item.CompanyId == command.CompanyId && item.SequenceNumber.HasValue)
            .MaxAsync(item => (int?)item.SequenceNumber, ct) ?? 0;
        if (maxSequence == int.MaxValue)
            return ServiceResult<CompanyTrainingProgramResponse>.Conflict(
                "Không thể cấp thêm số thứ tự cho chương trình của công ty.");

        var approved = program.Approve(reviewer, maxSequence + 1, DateTimeOffset.UtcNow);
        if (!approved.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(approved.Message);

        return await SaveDecision(
            program, reviewer.Id, "CompanyTrainingProgramApproved", ct);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        RejectCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var reviewer = await GetCompanyAdmin(command.CompanyId, ct);
        if (reviewer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");

        var rejected = program.Reject(
            reviewer, command.Request.Reason, DateTimeOffset.UtcNow);
        if (!rejected.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(rejected.Message);

        return await SaveDecision(
            program, reviewer.Id, "CompanyTrainingProgramRejected", ct);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        AssignCompanyTrainingProgramCommand command, CancellationToken ct)
    {
        var trainer = await GetActiveTrainer(command.CompanyId, ct);
        if (trainer is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");
        var newHire = await _db.Staffs.SingleOrDefaultAsync(item =>
            item.Id == command.Request.StaffId && item.CompanyId == command.CompanyId, ct);
        if (newHire is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy nhân sự được giao.");

        var assigned = program.AssignToNewHire(newHire, trainer, DateTimeOffset.UtcNow);
        if (!assigned.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(assigned.Message);

        return await SaveDecision(
            program, trainer.Id, "CompanyTrainingProgramAssigned", ct);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        UpdateCompanyTrainingTaskCommand command, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is not Staff staff ||
            !staff.IsVerified ||
            staff.Status != EntityStatus.Active ||
            !staff.IsActive ||
            staff.CompanyId != command.CompanyId)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadTrackedProgram(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound(
                "Không tìm thấy chương trình đào tạo.");

        var changed = program.SetTaskCompletion(
            command.TaskId, staff.Id, command.Request.IsCompleted, DateTimeOffset.UtcNow);
        if (!changed.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(changed.Message);

        return await SaveDecision(
            program, staff.Id, "CompanyTrainingTaskProgressUpdated", ct);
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
            .Include(item => item.Profile)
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
            .Include(item => item.CreatedByStaff).ThenInclude(item => item.Profile)
            .Include(item => item.ReviewedByAdmin).ThenInclude(item => item!.Profile)
            .Include(item => item.AssignedStaff).ThenInclude(item => item!.Profile)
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
