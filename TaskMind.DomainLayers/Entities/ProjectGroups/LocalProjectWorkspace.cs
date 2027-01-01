using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class LocalProjectWorkspace : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        [ForeignKey(nameof(RepositoryId))]
        public ProjectRepository Repository { get; private set; } = null!;
        public Guid MemberId { get; private set; }
        [ForeignKey(nameof(MemberId))]
        public CompanyProjectMember Member { get; private set; } = null!;
        public string DeviceName { get; private set; } = string.Empty;
        public Guid? BaseRevisionId { get; private set; }
        [ForeignKey(nameof(BaseRevisionId))]
        public ProjectRevision? BaseRevision { get; private set; }
        public LocalWorkspaceStatus WorkspaceStatus { get; private set; }

        private readonly List<WorkspaceSyncLog> _syncLogs = new();
        /// <summary>Lịch sử thiết bị đã tải mã, giữ lại cả khi đã thu hồi.</summary>
        public IReadOnlyCollection<WorkspaceSyncLog> SyncLogs => _syncLogs.AsReadOnly();

        private LocalProjectWorkspace() { }

        internal static ServiceResult<LocalProjectWorkspace> Create(Guid repositoryId, Guid memberId, string deviceName)
        {
            if (repositoryId == Guid.Empty || memberId == Guid.Empty || string.IsNullOrWhiteSpace(deviceName))
                return ServiceResult<LocalProjectWorkspace>.Failure("Thông tin vùng làm việc không hợp lệ.");
            return ServiceResult<LocalProjectWorkspace>.Success(new LocalProjectWorkspace
            {
                RepositoryId = repositoryId,
                MemberId = memberId,
                DeviceName = deviceName.Trim(),
                WorkspaceStatus = LocalWorkspaceStatus.Active
            });
        }

        internal ServiceResult Sync(Guid revisionId)
        {
            if (WorkspaceStatus != LocalWorkspaceStatus.Active || revisionId == Guid.Empty)
                return ServiceResult.Failure("Không thể đồng bộ.");
            BaseRevisionId = revisionId; MarkUpdated();
            _syncLogs.Add(WorkspaceSyncLog.Create(Id, revisionId, DateTime.UtcNow));
            return ServiceResult.Success();
        }

        internal void Revoke() { WorkspaceStatus = LocalWorkspaceStatus.Revoked; MarkUpdated(); }
    }
