using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles saving a new file version and retaining the previous one.</summary>
public sealed class SaveStorageFileVersionHandler
    : IRequestHandler<SaveStorageFileVersionCommand, ServiceResult<StorageFileVersionDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public SaveStorageFileVersionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<StorageFileVersionDto>> Handle(
        SaveStorageFileVersionCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryProjectEnvironment(command.Environment, out var environment) ||
            environment is null)
            return ServiceResult<StorageFileVersionDto>.Failure("Môi trường dự án không hợp lệ.");
        var normalizedPath = StorageFile.NormalizeTargetPath(command.Request.Path);
        if (!normalizedPath.IsSuccess || normalizedPath.Data is null)
            return ServiceResult<StorageFileVersionDto>.Failure(normalizedPath.Message);

        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<StorageFileVersionDto>.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult<StorageFileVersionDto>.NotFound("Không tìm thấy dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress)
            return ServiceResult<StorageFileVersionDto>.Failure("Không thể lưu phiên bản file khi dự án không hoạt động.");
        if (await ProjectResourceRules.GetActiveMember(_db, project.Id, actor.Id, ct) is null)
            return ServiceResult<StorageFileVersionDto>.Forbidden(
                "Cần là thành viên đang hoạt động của dự án.");

        var repository = await _db.ProjectRepositories.SingleOrDefaultAsync(
            item => item.ProjectId == project.Id, ct);
        if (repository is null)
            return ServiceResult<StorageFileVersionDto>.NotFound("Dự án chưa có kho tài nguyên.");

        var localFileId = StorageFile.GetLocalFileId(normalizedPath.Data);
        var versions = await _db.StorageFiles.Where(item =>
                item.RepositoryId == repository.Id &&
                item.Environment == environment.Value &&
                item.LocalFileId == localFileId)
            .ToListAsync(ct);
        var created = StorageFile.CreateNextVersion(
            versions,
            command.Request.StorageObjectRef,
            normalizedPath.Data,
            command.Request.Version,
            command.Request.Description,
            environment.Value,
            actor.Id,
            repository.Id);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<StorageFileVersionDto>.Failure(created.Message);

        _db.StorageFiles.Add(created.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<StorageFileVersionDto>.Failure(
                "Phiên bản file vừa được cập nhật bởi một thao tác khác; hãy tải lại lịch sử file.");
        }

        return ServiceResult<StorageFileVersionDto>.Success(
            StorageFileVersionDto.FromEntity(
                created.Data,
                actor.Name,
                repository.StorageProvider == ProjectStorageProvider.GoogleDrive),
            "Đã lưu phiên bản file.");
    }
}
