using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project repository creation workflow.</summary>
public sealed class CreateProjectRepositoryHandler
    : IRequestHandler<CreateProjectRepositoryCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CreateProjectRepositoryHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to create a project repository.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateProjectRepositoryCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Request.StorageProvider, out ProjectStorageProvider? provider) ||
            provider is null)
            return ServiceResult<Guid>.Failure("Nhà cung cấp lưu trữ không hợp lệ.");
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManage(_db, actor, project, ct))
            return ServiceResult<Guid>.Forbidden();
        if (project.ProjectStatus != ProjectStatus.InProgress)
            return ServiceResult<Guid>.Failure("Chỉ có thể cấu hình kho cho dự án đang thực hiện.");
        if (await _db.ProjectRepositories.AnyAsync(item => item.ProjectId == project.Id, ct))
            return ServiceResult<Guid>.Failure("Dự án đã có kho tài nguyên.");
        var result = ProjectRepository.Create(project.Id, provider.Value, command.Request.StorageRootRef);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.ProjectRepositories.Add(result.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã tạo kho metadata cho dự án.");
    }
}
