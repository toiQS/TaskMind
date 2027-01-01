using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class WorkspaceSyncLog : EntityBase
    {
        public Guid WorkspaceId { get; private set; }
        public Guid RevisionId { get; private set; }
        public DateTime SyncedAtUtc { get; private set; }

        private WorkspaceSyncLog() { }

        internal static WorkspaceSyncLog Create(Guid workspaceId, Guid revisionId, DateTime syncedAtUtc) =>
            new() { WorkspaceId = workspaceId, RevisionId = revisionId, SyncedAtUtc = syncedAtUtc };
    }
