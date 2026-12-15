using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles retrieving a file's version history.</summary>
public sealed class ListStorageFileVersionsHandler
    : IRequestHandler<ListStorageFileVersionsQuery, ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListStorageFileVersionsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>> Handle(
        ListStorageFileVersionsQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.LocalFileId) ||
            query.LocalFileId.Length > 200 ||
            query.LocalFileId.Any(char.IsControl))
            return ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>.Failure(
                "LocalFileId không hợp lệ.");

        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null)
            return ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectResourceRules.CanAccessRepository(_db, actor, project, ct))
            return ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>.Forbidden();

        var repositoryId = await _db.ProjectRepositories
            .Where(item => item.ProjectId == project.Id)
            .Select(item => (Guid?)item.Id)
            .SingleOrDefaultAsync(ct);
        if (!repositoryId.HasValue)
            return ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>.NotFound(
                "Dự án chưa có kho tài nguyên.");

        var files = await _db.StorageFiles.AsNoTracking()
            .Where(item => item.RepositoryId == repositoryId.Value &&
                           item.LocalFileId == query.LocalFileId.Trim())
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .ToArrayAsync(ct);
        if (files.Length == 0)
            return ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>.NotFound(
                "Không tìm thấy lịch sử phiên bản file.");

        var versions = files.Select(StorageFileVersionDto.FromEntity).ToArray();
        return ServiceResult<IReadOnlyCollection<StorageFileVersionDto>>.Success(versions);
    }
}
