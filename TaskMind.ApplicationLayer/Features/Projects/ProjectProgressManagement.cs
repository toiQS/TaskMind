using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectMilestoneRequirementDto(
    Guid Id,
    string Title,
    int Weight,
    Guid? AssigneeAccountId,
    bool IsCompleted);

public sealed record ProjectMilestoneDto(
    Guid Id,
    string Title,
    DateTimeOffset? DueAtUtc,
    int ProgressPercent,
    int TotalWeight,
    int CompletedWeight,
    IReadOnlyCollection<ProjectMilestoneRequirementDto> Requirements);

public sealed record ProjectProgressDto(
    Guid ProjectId,
    int ProgressPercent,
    IReadOnlyCollection<ProjectMilestoneDto> Milestones);

public sealed record CreateProjectMilestoneRequest(
    string Title,
    DateTimeOffset? DueAtUtc,
    IReadOnlyCollection<ProjectMilestoneRequirementRequest>? Requirements = null);

public sealed record ProjectMilestoneRequirementRequest(
    string Title,
    int Weight,
    Guid? AssigneeAccountId = null);
public sealed record UpdateProjectMilestoneRequest(string Title, DateTimeOffset? DueAtUtc);
public sealed record AddProjectMilestoneRequirementRequest(
    string Title,
    int Weight,
    Guid? AssigneeAccountId = null);
public sealed record SetProjectMilestoneRequirementCompletionRequest(bool IsCompleted);

public sealed record GetProjectProgressQuery(Guid ProjectId)
    : IRequest<ServiceResult<ProjectProgressDto>>;
public sealed record CreateProjectMilestoneCommand(
    Guid ProjectId,
    CreateProjectMilestoneRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record UpdateProjectMilestoneCommand(
    Guid ProjectId,
    Guid MilestoneId,
    UpdateProjectMilestoneRequest Request)
    : IRequest<ServiceResult>;
public sealed record DeleteProjectMilestoneCommand(Guid ProjectId, Guid MilestoneId)
    : IRequest<ServiceResult>;
public sealed record AddProjectMilestoneRequirementCommand(
    Guid ProjectId,
    Guid MilestoneId,
    AddProjectMilestoneRequirementRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record RemoveProjectMilestoneRequirementCommand(
    Guid ProjectId,
    Guid MilestoneId,
    Guid RequirementId)
    : IRequest<ServiceResult>;
public sealed record SetProjectMilestoneRequirementCompletionCommand(
    Guid ProjectId,
    Guid MilestoneId,
    Guid RequirementId,
    bool IsCompleted)
    : IRequest<ServiceResult>;

public sealed class ProjectProgressHandlers :
    IRequestHandler<GetProjectProgressQuery, ServiceResult<ProjectProgressDto>>,
    IRequestHandler<CreateProjectMilestoneCommand, ServiceResult<Guid>>,
    IRequestHandler<UpdateProjectMilestoneCommand, ServiceResult>,
    IRequestHandler<DeleteProjectMilestoneCommand, ServiceResult>,
    IRequestHandler<AddProjectMilestoneRequirementCommand, ServiceResult<Guid>>,
    IRequestHandler<RemoveProjectMilestoneRequirementCommand, ServiceResult>,
    IRequestHandler<SetProjectMilestoneRequirementCompletionCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ProjectProgressHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ProjectProgressDto>> Handle(
        GetProjectProgressQuery query,
        CancellationToken ct)
    {
        var project = await LoadProject(query.ProjectId, ct);
        if (project is null)
            return ServiceResult<ProjectProgressDto>.NotFound("Không tìm thấy dự án.");
        var account = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanView(_db, account, project, ct))
            return ServiceResult<ProjectProgressDto>.Forbidden();

        return ServiceResult<ProjectProgressDto>.Success(new ProjectProgressDto(
            project.Id,
            project.ProgressPercent,
            project.Milestones.OrderBy(item => item.DueAtUtc).ThenBy(item => item.Id)
                .Select(ToDto).ToArray()));
    }

    public async Task<ServiceResult<Guid>> Handle(
        CreateProjectMilestoneCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult<Guid>.Forbidden();

        var result = project.AddMilestone(
            actor!.Id,
            command.Request.Title,
            command.Request.DueAtUtc,
            command.Request.Requirements?.Select(item =>
                new ProjectMilestoneRequirementInput(item.Title, item.Weight, item.AssigneeAccountId)));
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);

        _db.Entry(result.Data).State = EntityState.Added;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã tạo giai đoạn dự án.");
    }

    public async Task<ServiceResult> Handle(
        UpdateProjectMilestoneCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult.Forbidden();

        var result = project.UpdateMilestone(
            actor!.Id, command.MilestoneId, command.Request.Title, command.Request.DueAtUtc);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật giai đoạn dự án.");
    }

    public async Task<ServiceResult> Handle(
        DeleteProjectMilestoneCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult.Forbidden();

        var result = project.RemoveMilestone(actor!.Id, command.MilestoneId);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã xóa giai đoạn dự án.");
    }

    public async Task<ServiceResult<Guid>> Handle(
        AddProjectMilestoneRequirementCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult<Guid>.Forbidden();

        var result = project.AddMilestoneRequirement(
            actor!.Id,
            command.MilestoneId,
            command.Request.Title,
            command.Request.Weight,
            command.Request.AssigneeAccountId);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.Entry(result.Data).State = EntityState.Added;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã thêm yêu cầu vào giai đoạn.");
    }

    public async Task<ServiceResult> Handle(
        RemoveProjectMilestoneRequirementCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult.Forbidden();

        var result = project.RemoveMilestoneRequirement(
            actor!.Id, command.MilestoneId, command.RequirementId);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã xóa yêu cầu khỏi giai đoạn.");
    }

    public async Task<ServiceResult> Handle(
        SetProjectMilestoneRequirementCompletionCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.IsActiveProjectMember(_db, actor, project.Id, ct))
            return ServiceResult.Forbidden("Chỉ thành viên đang hoạt động của dự án được cập nhật yêu cầu.");

        var result = project.SetMilestoneRequirementCompletion(
            actor!.Id, command.MilestoneId, command.RequirementId, command.IsCompleted);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật tiến độ yêu cầu.");
    }

    private Task<Project?> LoadProject(Guid projectId, CancellationToken ct) =>
        _db.Projects
            .Include(item => item.Members)
            .Include(item => item.Milestones)
            .ThenInclude(item => item.Requirements)
            .SingleOrDefaultAsync(item => item.Id == projectId, ct);

    private static ProjectMilestoneDto ToDto(ProjectMilestone milestone) => new(
        milestone.Id,
        milestone.Title,
        milestone.DueAtUtc,
        milestone.ProgressPercent,
        milestone.TotalWeight,
        milestone.CompletedWeight,
        milestone.Requirements.OrderBy(item => item.Id)
            .Select(item => new ProjectMilestoneRequirementDto(
                item.Id,
                item.Title,
                item.Weight,
                item.AssigneeAccountId,
                item.IsCompleted)).ToArray());
}
