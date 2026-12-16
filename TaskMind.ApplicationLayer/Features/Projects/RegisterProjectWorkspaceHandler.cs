using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project workspace registration workflow.</summary>
public sealed class RegisterProjectWorkspaceHandler
    : IRequestHandler<RegisterProjectWorkspaceCommand, ServiceResult<ProjectWorkspaceDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public RegisterProjectWorkspaceHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to register a project workspace.</summary>
    public async Task<ServiceResult<ProjectWorkspaceDto>> Handle(
        RegisterProjectWorkspaceCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Request.Environment, out ProjectEnvironmentType? environment) ||
            environment is null)
            return ServiceResult<ProjectWorkspaceDto>.Failure("Môi trường dự án không hợp lệ.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<ProjectWorkspaceDto>.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectWorkspaceDto>.NotFound("Không tìm thấy dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress ||
            await ProjectResourceRules.GetActiveMember(_db, project.Id, actor.Id, ct) is null)
            return ServiceResult<ProjectWorkspaceDto>.Forbidden("Cần là thành viên đang hoạt động của dự án.");
        var repository = await _db.ProjectRepositories.Include(item => item.Environments)
            .SingleOrDefaultAsync(item => item.ProjectId == project.Id, ct);
        if (repository is null)
            return ServiceResult<ProjectWorkspaceDto>.NotFound("Dự án chưa có kho tài nguyên.");
        if (string.IsNullOrWhiteSpace(command.Request.DeviceName) || command.Request.DeviceName.Length > 200)
            return ServiceResult<ProjectWorkspaceDto>.Failure("Tên thiết bị không hợp lệ.");
        var baseRevisionId = repository.GetEnvironment(environment.Value)?.CurrentRevisionId;
        var workspace = await _db.LocalProjectWorkspaces.SingleOrDefaultAsync(item =>
            item.RepositoryId == repository.Id &&
            item.AccountId == actor.Id &&
            item.DeviceName == command.Request.DeviceName.Trim() &&
            item.Environment == environment.Value, ct);
        if (workspace is null)
        {
            var result = LocalProjectWorkspace.Create(
                repository.Id, actor.Id, command.Request.DeviceName, environment.Value, baseRevisionId);
            if (!result.IsSuccess || result.Data is null)
                return ServiceResult<ProjectWorkspaceDto>.Failure(result.Message);
            workspace = result.Data;
            _db.LocalProjectWorkspaces.Add(workspace);
        }
        else
        {
            workspace.Reactivate();
            workspace.Sync(baseRevisionId);
        }
        var response = ProjectResourceMappings.ToDto(workspace);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<ProjectWorkspaceDto>.Success(response);
    }
}
