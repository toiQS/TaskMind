using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Companies;

public sealed record ListCompanyTrainingProgramsQuery(
    Guid CompanyId,
    string? Status,
    int Page,
    int PageSize) : IRequest<ServiceResult<PageResult<CompanyTrainingProgramResponse>>>;

public sealed record GetCompanyTrainingProgramQuery(Guid CompanyId, Guid ProgramId)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record SubmitCompanyTrainingProgramCommand(
    Guid CompanyId,
    SubmitCompanyTrainingProgramRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record ApproveCompanyTrainingProgramCommand(Guid CompanyId, Guid ProgramId)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record RejectCompanyTrainingProgramCommand(
    Guid CompanyId,
    Guid ProgramId,
    RejectCompanyTrainingProgramRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record AssignCompanyTrainingProgramCommand(
    Guid CompanyId,
    Guid ProgramId,
    AssignCompanyTrainingProgramRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed record UpdateCompanyTrainingTaskCommand(
    Guid CompanyId,
    Guid ProgramId,
    Guid TaskId,
    UpdateCompanyTrainingTaskRequest Request)
    : IRequest<ServiceResult<CompanyTrainingProgramResponse>>;

public sealed class CompanyTrainingProgramHandlers(
    IApplicationDbContext db,
    ICurrentSessionProvider session) :
    IRequestHandler<ListCompanyTrainingProgramsQuery, ServiceResult<PageResult<CompanyTrainingProgramResponse>>>,
    IRequestHandler<GetCompanyTrainingProgramQuery, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<SubmitCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<ApproveCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<RejectCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<AssignCompanyTrainingProgramCommand, ServiceResult<CompanyTrainingProgramResponse>>,
    IRequestHandler<UpdateCompanyTrainingTaskCommand, ServiceResult<CompanyTrainingProgramResponse>>
{
    public async Task<ServiceResult<PageResult<CompanyTrainingProgramResponse>>> Handle(
        ListCompanyTrainingProgramsQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Unauthorized();
        var company = await LoadCompanyAsync(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.NotFound("Không tìm thấy công ty.");
        if (!company.IsActiveMember(userId))
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Forbidden();

        CompanyTrainingProgramStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<CompanyTrainingProgramStatus>(query.Status, true, out var parsed) ||
                !Enum.IsDefined(parsed))
                return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Failure("Trạng thái chương trình không hợp lệ.");
            status = parsed;
        }

        var source = db.CompanyTrainingPrograms.AsNoTracking()
            .Where(program => program.CompanyId == query.CompanyId);
        if (status is { } selectedStatus)
            source = source.Where(program => program.Progress == selectedStatus);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var programs = await source.Include(program => program.Tasks)
            .OrderByDescending(program => program.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var results = await ToResponsesAsync(programs, ct);
        return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Success(
            new(results, page, size, total));
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        GetCompanyTrainingProgramQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.IsActiveMember(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();

        var program = await LoadProgramAsync(query.CompanyId, query.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy chương trình đào tạo.");
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0]);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        SubmitCompanyTrainingProgramCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserTrain(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();
        if (command.Request.Tasks is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure("Danh sách nhiệm vụ là bắt buộc.");

        var requestedTasks = command.Request.Tasks
            .Select(task => (task.ProjectId, task.Requirement))
            .ToArray();
        var projectIds = requestedTasks.Select(task => task.ProjectId).Distinct().ToArray();
        var projectCount = await db.CompanyProjects.CountAsync(
            project => project.CompanyId == command.CompanyId && projectIds.Contains(project.Id), ct);
        if (projectCount != projectIds.Length)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(
                "Mọi nhiệm vụ phải tham chiếu đến dự án thuộc cùng công ty.");

        var created = CompanyTrainingProgram.Submit(
            command.CompanyId, userId, command.Request.Title, command.Request.Topic,
            command.Request.Requirements, requestedTasks);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(created.Message);

        var newProgram = created.Data;
        db.CompanyTrainingPrograms.Add(newProgram);
        await db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([newProgram], ct))[0], "Đã gửi chương trình đào tạo.");
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        ApproveCompanyTrainingProgramCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserApproveTraining(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();
        var program = await LoadProgramAsync(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy chương trình đào tạo.");
        if (program.Progress != CompanyTrainingProgramStatus.PendingApproval)
            return ServiceResult<CompanyTrainingProgramResponse>.Conflict("Chương trình không còn chờ duyệt.");

        var sequence = company.ReserveTrainingProgramSequence(userId);
        if (!sequence.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden(sequence.Message);
        var approved = program.Approve(userId, sequence.Data);
        if (!approved.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(approved.Message);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<CompanyTrainingProgramResponse>.Conflict(
                "Chương trình công ty vừa được cập nhật. Tải lại rồi thử lại.");
        }

        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0], approved.Message);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        RejectCompanyTrainingProgramCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserApproveTraining(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();
        var program = await LoadProgramAsync(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy chương trình đào tạo.");

        var rejected = program.Reject(userId, command.Request.Reason);
        if (!rejected.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(rejected.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0], rejected.Message);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        AssignCompanyTrainingProgramCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserApproveTraining(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();
        if (!company.IsActiveStaffMember(command.Request.StaffId))
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(
                "Nhân viên được giao phải là thành viên đang hoạt động của công ty.");
        var program = await LoadProgramAsync(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy chương trình đào tạo.");

        var assigned = program.Assign(command.Request.StaffId);
        if (!assigned.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(assigned.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0], assigned.Message);
    }

    public async Task<ServiceResult<CompanyTrainingProgramResponse>> Handle(
        UpdateCompanyTrainingTaskCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyTrainingProgramResponse>.Unauthorized();
        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy công ty.");
        if (!company.IsActiveStaffMember(userId))
            return ServiceResult<CompanyTrainingProgramResponse>.Forbidden();
        var program = await LoadProgramAsync(command.CompanyId, command.ProgramId, ct);
        if (program is null)
            return ServiceResult<CompanyTrainingProgramResponse>.NotFound("Không tìm thấy chương trình đào tạo.");

        var updated = program.UpdateTask(userId, command.TaskId, command.Request.IsCompleted);
        if (!updated.IsSuccess)
            return ServiceResult<CompanyTrainingProgramResponse>.Failure(updated.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<CompanyTrainingProgramResponse>.Success(
            (await ToResponsesAsync([program], ct))[0], updated.Message);
    }

    private async Task<Company?> LoadCompanyAsync(Guid companyId, CancellationToken ct) =>
        await db.Companies
            .Include(company => company.Members)
            .Include(company => company.Departments).ThenInclude(department => department.Members)
            .SingleOrDefaultAsync(company => company.Id == companyId, ct);

    private Task<CompanyTrainingProgram?> LoadProgramAsync(
        Guid companyId,
        Guid programId,
        CancellationToken ct) =>
        db.CompanyTrainingPrograms.Include(program => program.Tasks)
            .SingleOrDefaultAsync(program => program.Id == programId && program.CompanyId == companyId, ct);

    private async Task<CompanyTrainingProgramResponse[]> ToResponsesAsync(
        IReadOnlyCollection<CompanyTrainingProgram> programs,
        CancellationToken ct)
    {
        var userIds = programs.SelectMany(program => new[]
            {
                program.CreatedByUserId,
                program.ReviewedByUserId,
                program.AssignedStaffId
            })
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToArray();
        var users = await db.Users.AsNoTracking().Where(user => userIds.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.Profile.FirstName,
                user.Profile.LastName,
                user.Profile.NickName
            })
            .ToListAsync(ct);
        var names = users.ToDictionary(user => user.Id,
            user => DisplayName(user.LastName, user.FirstName, user.NickName));
        var projectIds = programs.SelectMany(program => program.Tasks)
            .Select(task => task.ProjectId).Distinct().ToArray();
        var projects = await db.CompanyProjects.AsNoTracking()
            .Where(project => projectIds.Contains(project.Id))
            .Select(project => new { project.Id, project.Project.Title })
            .ToListAsync(ct);
        var projectNames = projects.ToDictionary(project => project.Id, project => project.Title);

        return programs.Select(program => new CompanyTrainingProgramResponse(
            program.Id,
            program.CompanyId,
            program.Title,
            program.Topic,
            program.Requirements,
            program.Progress.ToString(),
            program.SequenceNumber,
            NameOf(names, program.CreatedByUserId),
            new DateTimeOffset(DateTime.SpecifyKind(program.CreateAt, DateTimeKind.Utc)),
            program.ReviewNote,
            program.ReviewedByUserId is { } reviewerId ? NameOf(names, reviewerId) : null,
            program.ReviewedAtUtc,
            program.AssignedStaffId,
            program.AssignedStaffId is { } staffId ? NameOf(names, staffId) : null,
            program.AssignedAtUtc,
            program.Tasks.Count(task => task.IsCompleted),
            program.Tasks.Count == 0 ? 0 : program.Tasks.Count(task => task.IsCompleted) * 100 / program.Tasks.Count,
            program.Progress == CompanyTrainingProgramStatus.Completed,
            program.Tasks.Select(task => new CompanyTrainingTaskResponse(
                task.Id,
                task.ProjectId,
                projectNames.GetValueOrDefault(task.ProjectId, task.ProjectId.ToString()),
                task.Requirement,
                task.IsCompleted,
                task.CompletedAtUtc)).ToArray()))
            .ToArray();
    }

    private static string NameOf(IReadOnlyDictionary<Guid, string> names, Guid id) =>
        names.GetValueOrDefault(id, id.ToString());

    private static string DisplayName(string lastName, string firstName, string nickName)
    {
        var name = $"{lastName} {firstName}".Trim();
        return name.Length > 0 ? name : nickName;
    }
}
