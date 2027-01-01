using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class RevisionReview : EntityBase
    {
        public Guid RevisionId { get; private set; }
        [ForeignKey(nameof(RevisionId))]
        public ProjectRevision Revision { get; private set; } = null!;
        public Guid ReviewerMemberId { get; private set; }
        [ForeignKey(nameof(ReviewerMemberId))]
        public CompanyProjectMember ReviewerMember { get; private set; } = null!;
        /// <summary>Vai trò của người duyệt tại thời điểm duyệt.</summary>
        public ProjectRole ReviewerRole { get; private set; }
        /// <summary>Vị trí mà lượt duyệt này đáp ứng.</summary>
        public ProjectRole ApprovedAs { get; private set; }
        public ProjectEnvironmentType Target { get; private set; }
        public RevisionReviewResult Result { get; private set; }
        public string Comment { get; private set; } = string.Empty;

        private RevisionReview() { }
        internal RevisionReview(Guid revisionId, Guid reviewerId, ProjectRole reviewerRole,
            ProjectRole approvedAs, ProjectEnvironmentType target,
            RevisionReviewResult result, string comment)
        {
            RevisionId = revisionId;
            ReviewerMemberId = reviewerId;
            ReviewerRole = reviewerRole;
            ApprovedAs = approvedAs;
            Target = target;
            Result = result;
            Comment = comment;
        }
    }
