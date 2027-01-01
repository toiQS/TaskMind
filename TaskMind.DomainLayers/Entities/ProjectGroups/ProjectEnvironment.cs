using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class ProjectEnvironment : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        [ForeignKey(nameof(RepositoryId))]
        public ProjectRepository Repository { get; private set; } = null!;
        public ProjectEnvironmentType Type { get; private set; }
        public Guid? CurrentRevisionId { get; private set; }
        [ForeignKey(nameof(CurrentRevisionId))]
        public ProjectRevision? CurrentRevision { get; private set; }

        private ProjectEnvironment() { }
        internal ProjectEnvironment(Guid repositoryId, ProjectEnvironmentType type)
        {
            RepositoryId = repositoryId;
            Type = type;
        }

        internal void MoveTo(Guid revisionId) { CurrentRevisionId = revisionId; MarkUpdated(); }
    }
