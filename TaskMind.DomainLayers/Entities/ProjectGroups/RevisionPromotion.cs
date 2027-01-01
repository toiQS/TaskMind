using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class RevisionPromotion : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        [ForeignKey(nameof(RepositoryId))]
        public ProjectRepository Repository { get; private set; } = null!;
        public Guid RevisionId { get; private set; }
        [ForeignKey(nameof(RevisionId))]
        public ProjectRevision Revision { get; private set; } = null!;
        public ProjectEnvironmentType Target { get; private set; }
        public Guid ActorMemberId { get; private set; }
        [ForeignKey(nameof(ActorMemberId))]
        public CompanyProjectMember ActorMember { get; private set; } = null!;
        public DateTimeOffset PromotedAtUtc { get; private set; }

        private RevisionPromotion() { }
        internal RevisionPromotion(Guid repositoryId, Guid revisionId, ProjectEnvironmentType target, Guid actorId)
        {
            RepositoryId = repositoryId;
            RevisionId = revisionId;
            Target = target;
            ActorMemberId = actorId;
            PromotedAtUtc = DateTimeOffset.UtcNow;
        }
    }
