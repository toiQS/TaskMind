using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record CreateProjectEnvironmentCommand(
    Guid ProjectId, ProjectEnvironmentRequest Request)
    : IRequest<ServiceResult<ProjectEnvironmentResult>>;

public sealed record UpdateProjectEnvironmentCommand(
    Guid ProjectId, Guid EnvironmentId, ProjectEnvironmentRequest Request)
    : IRequest<ServiceResult<ProjectEnvironmentResult>>;

public sealed record DeleteProjectEnvironmentCommand(Guid ProjectId, Guid EnvironmentId)
    : IRequest<ServiceResult>;

public sealed class ManageProjectEnvironmentHandlers :
    IRequestHandler<CreateProjectEnvironmentCommand, ServiceResult<ProjectEnvironmentResult>>,
    IRequestHandler<UpdateProjectEnvironmentCommand, ServiceResult<ProjectEnvironmentResult>>,
    IRequestHandler<DeleteProjectEnvironmentCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ManageProjectEnvironmentHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ProjectEnvironmentResult>> Handle(
        CreateProjectEnvironmentCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryProjectEnvironment(command.Request.Name, out var environmentType) ||
            environmentType is null)
            return ServiceResult<ProjectEnvironmentResult>.Failure("Môi trường dự án không hợp lệ.");
        var access = await GetManageableRepository(command.ProjectId, ct);
        if (access.Status.HasValue)
            return FailureWithResult(access.Status.Value, access.Message);
        var repository = access.Repository!;
        var environment = repository!.GetEnvironment(environmentType.Value);
        if (environment is null)
            return ServiceResult<ProjectEnvironmentResult>.NotFound("Không tìm thấy môi trường dự án.");
        if (environment.IsConfigured)
            return ServiceResult<ProjectEnvironmentResult>.Conflict("Môi trường dự án đã được cấu hình.");
        var configured = environment.Configure(command.Request.RepositoryPath, command.Request.Branch);
        if (!configured.IsSuccess)
            return ServiceResult<ProjectEnvironmentResult>.Failure(configured.Message);
        var audit = AuditLog.Record(_session.GetUserId()!.Value,
            "ProjectEnvironmentConfigured", nameof(ProjectRepository), repository.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<ProjectEnvironmentResult>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<ProjectEnvironmentResult>.Success(ToResult(environment));
    }

    public async Task<ServiceResult<ProjectEnvironmentResult>> Handle(
        UpdateProjectEnvironmentCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryProjectEnvironment(command.Request.Name, out var environmentType) ||
            environmentType is null)
            return ServiceResult<ProjectEnvironmentResult>.Failure("Môi trường dự án không hợp lệ.");
        var access = await GetManageableRepository(command.ProjectId, ct);
        if (access.Status.HasValue)
            return FailureWithResult(access.Status.Value, access.Message);
        var repository = access.Repository!;
        var environment = repository.Environments.SingleOrDefault(item => item.Id == command.EnvironmentId);
        if (environment is null)
            return ServiceResult<ProjectEnvironmentResult>.NotFound("Không tìm thấy môi trường dự án.");
        if (environment.Environment != environmentType.Value)
            return ServiceResult<ProjectEnvironmentResult>.Failure(
                "Tên môi trường không khớp với môi trường cần cập nhật.");
        var configured = environment.Configure(command.Request.RepositoryPath, command.Request.Branch);
        if (!configured.IsSuccess)
            return ServiceResult<ProjectEnvironmentResult>.Failure(configured.Message);
        var audit = AuditLog.Record(_session.GetUserId()!.Value,
            "ProjectEnvironmentUpdated", nameof(ProjectRepository), repository.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<ProjectEnvironmentResult>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<ProjectEnvironmentResult>.Success(ToResult(environment));
    }

    public async Task<ServiceResult> Handle(DeleteProjectEnvironmentCommand command, CancellationToken ct)
    {
        var access = await GetManageableRepository(command.ProjectId, ct);
        if (access.Status.HasValue)
            return FailureWithoutResult(access.Status.Value, access.Message);
        var repository = access.Repository!;
        var environment = repository.Environments.SingleOrDefault(item => item.Id == command.EnvironmentId);
        if (environment is null)
            return ServiceResult.NotFound("Không tìm thấy môi trường dự án.");
        if (!environment.IsConfigured)
            return ServiceResult.Failure("Môi trường dự án chưa được cấu hình.");
        environment.ClearConfiguration();
        var audit = AuditLog.Record(_session.GetUserId()!.Value,
            "ProjectEnvironmentConfigurationRemoved", nameof(ProjectRepository), repository.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã xóa cấu hình môi trường dự án.");
    }

    private async Task<RepositoryAccess> GetManageableRepository(Guid projectId, CancellationToken ct)
    {
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == projectId, ct);
        if (project is null)
            return new RepositoryAccess(null, ResultStatus.NotFound, "Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManage(_db, actor, project, ct))
            return new RepositoryAccess(null, ResultStatus.Forbidden, "Không có quyền quản lý môi trường dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress)
            return new RepositoryAccess(null, ResultStatus.Failed,
                "Chỉ có thể cấu hình môi trường cho dự án đang thực hiện.");
        var repository = await _db.ProjectRepositories
            .Include(item => item.Environments)
            .SingleOrDefaultAsync(item => item.ProjectId == projectId, ct);
        return repository is null
            ? new RepositoryAccess(null, ResultStatus.NotFound, "Dự án chưa có kho tài nguyên.")
            : new RepositoryAccess(repository, null, string.Empty);
    }

    private static ProjectEnvironmentResult ToResult(ProjectEnvironment environment) =>
        new(environment.Id, environment.Environment.ToString(), environment.RepositoryPath,
            environment.Branch, environment.IsConfigured ? "Configured" : "Unconfigured");

    private static ServiceResult<ProjectEnvironmentResult> FailureWithResult(ResultStatus status, string message) =>
        status switch
        {
            ResultStatus.NotFound => ServiceResult<ProjectEnvironmentResult>.NotFound(message),
            ResultStatus.Forbidden => ServiceResult<ProjectEnvironmentResult>.Forbidden(message),
            _ => ServiceResult<ProjectEnvironmentResult>.Failure(message)
        };

    private static ServiceResult FailureWithoutResult(ResultStatus status, string message) =>
        status switch
        {
            ResultStatus.NotFound => ServiceResult.NotFound(message),
            ResultStatus.Forbidden => ServiceResult.Forbidden(message),
            _ => ServiceResult.Failure(message)
        };

    private sealed record RepositoryAccess(
        ProjectRepository? Repository, ResultStatus? Status, string Message);
}
