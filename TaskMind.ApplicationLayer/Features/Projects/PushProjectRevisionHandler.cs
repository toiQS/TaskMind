using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project revision push workflow.</summary>
public sealed class PushProjectRevisionHandler
    : IRequestHandler<PushProjectRevisionCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public PushProjectRevisionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to push project revision.</summary>
    public async Task<ServiceResult<Guid>> Handle(PushProjectRevisionCommand command, CancellationToken ct)
    {
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<Guid>.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress)
            return ServiceResult<Guid>.Failure("Không thể đẩy revision khi dự án không hoạt động.");
        if (await ProjectResourceRules.GetActiveMember(_db, project.Id, actor.Id, ct) is null)
            return ServiceResult<Guid>.Forbidden();
        var workspace = await _db.LocalProjectWorkspaces.SingleOrDefaultAsync(item =>
            item.Id == command.Request.WorkspaceId && item.AccountId == actor.Id, ct);
        if (workspace is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy vùng làm việc.");
        if (workspace.WorkspaceStatus != LocalWorkspaceStatus.Active ||
            workspace.Environment != ProjectEnvironmentType.Dev)
            return ServiceResult<Guid>.Forbidden("Chỉ vùng làm việc Dev đang hoạt động được phép đẩy revision.");
        var repository = await _db.ProjectRepositories.Include(item => item.Environments)
            .SingleOrDefaultAsync(item => item.Id == workspace.RepositoryId &&
                                           item.ProjectId == project.Id, ct);
        if (repository is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy kho tài nguyên.");
        var currentDevId = repository.GetEnvironment(ProjectEnvironmentType.Dev)?.CurrentRevisionId;
        if (command.Request.BaseRevisionId != workspace.BaseRevisionId ||
            workspace.BaseRevisionId != currentDevId)
            return ServiceResult<Guid>.Failure("Revision gốc đã cũ; hãy pull phiên bản Dev mới nhất trước khi push.");
        var created = ProjectRevision.Create(
            repository.Id,
            project.Id,
            currentDevId,
            command.Request.Message,
            actor.Id,
            command.Request.Files);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        var update = repository.SetDevRevision(created.Data.Id);
        if (!update.IsSuccess) return ServiceResult<Guid>.Failure(update.Message);
        workspace.Sync(created.Data.Id);
        _db.ProjectRevisions.Add(created.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<Guid>.Failure(
                "Revision gốc vừa được cập nhật bởi một thao tác khác; hãy pull phiên bản Dev mới nhất.");
        }
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã tạo revision Dev.");
    }
}
