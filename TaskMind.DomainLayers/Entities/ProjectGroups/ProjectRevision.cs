using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    /// <summary>Một commit. Nội dung file không đổi sau khi tạo.</summary>
    public class ProjectRevision : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        [ForeignKey(nameof(RepositoryId))]
        public ProjectRepository Repository { get; private set; } = null!;
        public Guid? ParentRevisionId { get; private set; }
        [ForeignKey(nameof(ParentRevisionId))]
        public ProjectRevision? ParentRevision { get; private set; }
        public Guid AuthorMemberId { get; private set; }
        [ForeignKey(nameof(AuthorMemberId))]
        public CompanyProjectMember AuthorMember { get; private set; } = null!;
        public string Message { get; private set; } = string.Empty;
        public DateTimeOffset CommittedAtUtc { get; private set; }
        public bool IsRedacted { get; private set; }

        private readonly List<RevisionFile> _files = new();
        public IReadOnlyCollection<RevisionFile> Files => _files.AsReadOnly();
        private readonly List<RevisionReview> _reviews = new();
        public IReadOnlyCollection<RevisionReview> Reviews => _reviews.AsReadOnly();

        public bool IsRejected => _reviews.Any(r => r.Result == RevisionReviewResult.Rejected);
        public static IReadOnlyList<ProjectRole> RequiredRoles(ProjectEnvironmentType target) => target switch
        {
            ProjectEnvironmentType.Test => new[] { ProjectRole.TechnicalLeader },
            ProjectEnvironmentType.Product => new[] { ProjectRole.QaQc, ProjectRole.ProjectManager },
            _ => Array.Empty<ProjectRole>()
        };

        public bool IsApprovedFor(ProjectEnvironmentType target) =>
            RequiredRoles(target).Count > 0 && RequiredRoles(target).All(role => _reviews.Any(r =>
                r.Target == target && r.ApprovedAs == role && r.Result == RevisionReviewResult.Approved));

        private ProjectRevision() { }
        internal ProjectRevision(Guid repositoryId, Guid? parentId, Guid authorId, string message,
            IEnumerable<RevisionFile> files)
        {
            RepositoryId = repositoryId;
            ParentRevisionId = parentId;
            AuthorMemberId = authorId;
            Message = message;
            CommittedAtUtc = DateTimeOffset.UtcNow;
            _files.AddRange(files);
        }

        internal ServiceResult AddReview(CompanyProjectMember reviewer, IEnumerable<ProjectRole> positions,
            ProjectEnvironmentType target,
            RevisionReviewResult result, string? comment)
        {
            if (IsRejected) return ServiceResult.Failure("Commit đã bị từ chối, hãy tạo commit mới.");
            if (_reviews.Any(r => r.ReviewerMemberId == reviewer.Id && r.Target == target))
                return ServiceResult.Conflict("Bạn đã duyệt giai đoạn này.");
            foreach (var position in positions)
                _reviews.Add(new RevisionReview(Id, reviewer.Id, reviewer.Role, position, target, result,
                    comment?.Trim() ?? string.Empty));
            MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult Redact()
        {
            if (IsRedacted) return ServiceResult.Conflict("Commit đã được che.");
            IsRedacted = true; MarkUpdated();
            return ServiceResult.Success();
        }
    }
