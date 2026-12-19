using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles retrieving a file's version history.</summary>
public sealed class ListStorageFileVersionsHandler
    : IRequestHandler<ListStorageFileVersionsQuery, ServiceResult<StorageFileVersionPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListStorageFileVersionsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<StorageFileVersionPageDto>> Handle(
        ListStorageFileVersionsQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<StorageFileVersionPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!ProjectRules.TryProjectEnvironment(query.Environment, out var environment) ||
            environment is null)
            return ServiceResult<StorageFileVersionPageDto>.Failure("Môi trường dự án không hợp lệ.");

        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null)
            return ServiceResult<StorageFileVersionPageDto>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectResourceRules.CanAccessRepository(_db, actor, project, ct))
            return ServiceResult<StorageFileVersionPageDto>.Forbidden();

        var repository = await _db.ProjectRepositories.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ProjectId == project.Id, ct);
        if (repository is null)
            return ServiceResult<StorageFileVersionPageDto>.NotFound(
                "Dự án chưa có kho tài nguyên.");

        var filesQuery = _db.StorageFiles.AsNoTracking()
            .Where(item => item.RepositoryId == repository.Id &&
                           item.Environment == environment.Value);
        if (!string.IsNullOrWhiteSpace(query.Path))
        {
            var normalizedPath = TaskMind.DomainLayer.TaskMind.Domain.Entities.StorageFile
                .NormalizeTargetPath(query.Path);
            if (!normalizedPath.IsSuccess || normalizedPath.Data is null)
                return ServiceResult<StorageFileVersionPageDto>.Failure(normalizedPath.Message);
            var localFileId = TaskMind.DomainLayer.TaskMind.Domain.Entities.StorageFile
                .GetLocalFileId(normalizedPath.Data);
            filesQuery = filesQuery.Where(item => item.LocalFileId == localFileId);
        }
        filesQuery = filesQuery.OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id);
        var totalCount = await filesQuery.CountAsync(ct);
        var files = await filesQuery.Skip(skip).Take(query.PageSize).ToArrayAsync(ct);
        var uploaderIds = files
            .Where(item => item.UploadedByAccountId.HasValue)
            .Select(item => item.UploadedByAccountId!.Value)
            .Distinct()
            .ToArray();
        var uploaders = await _db.Accounts.AsNoTracking()
            .Where(item => uploaderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, ct);

        var versions = files.Select(item => StorageFileVersionDto.FromEntity(
            item,
            item.UploadedByAccountId.HasValue &&
            uploaders.TryGetValue(item.UploadedByAccountId.Value, out var uploader)
                ? uploader
                : null,
            repository.StorageProvider == ProjectStorageProvider.GoogleDrive)).ToArray();
        return ServiceResult<StorageFileVersionPageDto>.Success(new StorageFileVersionPageDto(
            versions, query.Page, query.PageSize, totalCount));
    }
}
