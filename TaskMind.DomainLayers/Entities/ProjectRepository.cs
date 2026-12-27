using System;
using System.Collections.Generic;
using System.Linq;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    /// <summary>Kho của một dự án. Mọi thay đổi Dev/Test/Product đều đi qua đây.</summary>
    public class ProjectRepository : EntityBase
    {
        public Guid CompanyProjectId { get; private set; }
        public ProjectStorageProvider StorageProvider { get; private set; }
        public string StorageRootRef { get; private set; } = string.Empty;

        private readonly List<ProjectEnvironment> _environments = new();
        public IReadOnlyCollection<ProjectEnvironment> Environments => _environments.AsReadOnly();
        private readonly List<RevisionPromotion> _history = new();
        public IReadOnlyCollection<RevisionPromotion> History => _history.AsReadOnly();

        private ProjectRepository() { }

        public static ServiceResult<ProjectRepository> Create(Guid companyProjectId, ProjectStorageProvider provider, string rootRef)
        {
            if (companyProjectId == Guid.Empty || !Enum.IsDefined(provider) || string.IsNullOrWhiteSpace(rootRef))
                return ServiceResult<ProjectRepository>.Failure("Thông tin kho không hợp lệ.");
            var repo = new ProjectRepository
            {
                CompanyProjectId = companyProjectId,
                StorageProvider = provider,
                StorageRootRef = rootRef.Trim()
            };
            foreach (var type in Enum.GetValues<ProjectEnvironmentType>())
                repo._environments.Add(new ProjectEnvironment(repo.Id, type));
            return ServiceResult<ProjectRepository>.Success(repo);
        }

        private ProjectEnvironment Env(ProjectEnvironmentType type) => _environments.Single(x => x.Type == type);

        private bool IsMember(CompanyProjectMember m) =>
            m is not null && m.IsActive && m.CompanyProjectId == CompanyProjectId;

        private static bool IsApprover(ProjectRole role) =>
            role is ProjectRole.Owner or ProjectRole.TechnicalLeader or ProjectRole.QaQc;

        /// <param name="expectedParentId">Commit Dev mà người viết đang dựa vào (null nếu là commit đầu).</param>
        public ServiceResult<ProjectRevision> Commit(CompanyProjectMember author, Guid? expectedParentId,
            string message, IReadOnlyCollection<RevisionFile> files)
        {
            if (!IsMember(author))
                return ServiceResult<ProjectRevision>.Failure("Người viết không thuộc dự án.");
            var dev = Env(ProjectEnvironmentType.Dev);
            if (dev.CurrentRevisionId != expectedParentId)
                return ServiceResult<ProjectRevision>.Failure("Dev đã có commit mới, hãy đồng bộ lại.");
            if (string.IsNullOrWhiteSpace(message) || message.Length > 500)
                return ServiceResult<ProjectRevision>.Failure("Thông điệp bắt buộc, tối đa 500 ký tự.");
            if (files is null || files.Count == 0 || files.Any(f => f is null || !f.IsValid) ||
                files.Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() != files.Count)
                return ServiceResult<ProjectRevision>.Failure("Danh sách file không hợp lệ.");

            var revision = new ProjectRevision(Id, expectedParentId, author.Id, message.Trim(), files);
            dev.MoveTo(revision.Id);
            return ServiceResult<ProjectRevision>.Success(revision);
        }

        /// <summary>Duyệt để được lên môi trường target (Test hoặc Product).</summary>
        public ServiceResult Review(ProjectRevision revision, CompanyProjectMember reviewer,
            ProjectEnvironmentType target, RevisionReviewResult result, string? comment)
        {
            if (revision is null || revision.RepositoryId != Id)
                return ServiceResult.Failure("Commit không thuộc kho này.");
            if (!IsMember(reviewer) || !IsApprover(reviewer.Role) || reviewer.Id == revision.AuthorMemberId)
                return ServiceResult.Failure("Bạn không có quyền duyệt commit này.");
            if (target is not (ProjectEnvironmentType.Test or ProjectEnvironmentType.Product) || !Enum.IsDefined(result))
                return ServiceResult.Failure("Yêu cầu duyệt không hợp lệ.");
            if (target == ProjectEnvironmentType.Product && Env(ProjectEnvironmentType.Test).CurrentRevisionId != revision.Id)
                return ServiceResult.Failure("Commit phải đang ở Test mới được duyệt lên Product.");
            return revision.AddReview(reviewer.Id, target, result, comment);
        }

        public ServiceResult Promote(ProjectRevision revision, ProjectEnvironmentType target, CompanyProjectMember actor)
        {
            if (revision is null || revision.RepositoryId != Id || revision.IsRedacted)
                return ServiceResult.Failure("Commit không hợp lệ.");
            if (!IsMember(actor) || actor.Role is not (ProjectRole.Owner or ProjectRole.TechnicalLeader))
                return ServiceResult.Failure("Chỉ Owner hoặc TechnicalLeader được thăng cấp.");
            if (target is not (ProjectEnvironmentType.Test or ProjectEnvironmentType.Product))
                return ServiceResult.Failure("Chỉ thăng cấp lên Test hoặc Product.");
            if (revision.IsRejected || !revision.IsApprovedFor(target))
                return ServiceResult.Failure("Commit chưa được duyệt hoặc đã bị từ chối.");
            if (target == ProjectEnvironmentType.Product && Env(ProjectEnvironmentType.Test).CurrentRevisionId != revision.Id)
                return ServiceResult.Failure("Commit phải đang ở Test.");
            return Move(revision.Id, target, actor.Id);
        }

        /// <summary>Đưa Product về một commit từng chạy trên Product.</summary>
        public ServiceResult Rollback(ProjectRevision revision, CompanyProjectMember actor)
        {
            if (!IsMember(actor) || actor.Role is not (ProjectRole.Owner or ProjectRole.TechnicalLeader))
                return ServiceResult.Failure("Bạn không có quyền rollback.");
            if (revision is null || revision.IsRedacted || !_history.Any(h =>
                    h.RevisionId == revision.Id && h.Target == ProjectEnvironmentType.Product))
                return ServiceResult.Failure("Commit này chưa từng chạy trên Product.");
            return Move(revision.Id, ProjectEnvironmentType.Product, actor.Id);
        }

        private ServiceResult Move(Guid revisionId, ProjectEnvironmentType target, Guid actorId)
        {
            var env = Env(target);
            if (env.CurrentRevisionId == revisionId)
                return ServiceResult.Conflict("Môi trường đang chạy commit này.");
            env.MoveTo(revisionId);
            _history.Add(new RevisionPromotion(Id, revisionId, target, actorId));
            return ServiceResult.Success();
        }
    }

    public class ProjectEnvironment : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        public ProjectEnvironmentType Type { get; private set; }
        public Guid? CurrentRevisionId { get; private set; }

        private ProjectEnvironment() { }
        internal ProjectEnvironment(Guid repositoryId, ProjectEnvironmentType type)
        {
            RepositoryId = repositoryId;
            Type = type;
        }

        internal void MoveTo(Guid revisionId) { CurrentRevisionId = revisionId; MarkUpdated(); }
    }

    public sealed record RevisionFile(string Path, string StorageObjectRef, string ContentHash, long Size)
    {
        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Path) && !Path.StartsWith('/') && !Path.Contains(':') && !Path.Contains('\\') &&
            !Path.Split('/').Any(s => s is "" or "." or "..") &&
            !string.IsNullOrWhiteSpace(StorageObjectRef) && Size >= 0 &&
            ContentHash is { Length: 64 } && ContentHash.All(Uri.IsHexDigit);
    }

    /// <summary>Một commit. Nội dung file không đổi sau khi tạo.</summary>
    public class ProjectRevision : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        public Guid? ParentRevisionId { get; private set; }
        public Guid AuthorMemberId { get; private set; }
        public string Message { get; private set; } = string.Empty;
        public DateTimeOffset CommittedAtUtc { get; private set; }
        public bool IsRedacted { get; private set; }

        private readonly List<RevisionFile> _files = new();
        public IReadOnlyCollection<RevisionFile> Files => _files.AsReadOnly();
        private readonly List<RevisionReview> _reviews = new();
        public IReadOnlyCollection<RevisionReview> Reviews => _reviews.AsReadOnly();

        public bool IsRejected => _reviews.Any(r => r.Result == RevisionReviewResult.Rejected);
        public bool IsApprovedFor(ProjectEnvironmentType target) =>
            _reviews.Any(r => r.Target == target && r.Result == RevisionReviewResult.Approved);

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

        internal ServiceResult AddReview(Guid reviewerId, ProjectEnvironmentType target,
            RevisionReviewResult result, string? comment)
        {
            if (IsRejected) return ServiceResult.Failure("Commit đã bị từ chối, hãy tạo commit mới.");
            if (_reviews.Any(r => r.ReviewerMemberId == reviewerId && r.Target == target))
                return ServiceResult.Conflict("Bạn đã duyệt giai đoạn này.");
            _reviews.Add(new RevisionReview(Id, reviewerId, target, result, comment?.Trim() ?? string.Empty));
            return ServiceResult.Success();
        }

        public ServiceResult Redact()
        {
            if (IsRedacted) return ServiceResult.Conflict("Commit đã được che.");
            IsRedacted = true; MarkUpdated();
            return ServiceResult.Success();
        }
    }

    public class RevisionReview : EntityBase
    {
        public Guid RevisionId { get; private set; }
        public Guid ReviewerMemberId { get; private set; }
        public ProjectEnvironmentType Target { get; private set; }
        public RevisionReviewResult Result { get; private set; }
        public string Comment { get; private set; } = string.Empty;

        private RevisionReview() { }
        internal RevisionReview(Guid revisionId, Guid reviewerId, ProjectEnvironmentType target,
            RevisionReviewResult result, string comment)
        {
            RevisionId = revisionId;
            ReviewerMemberId = reviewerId;
            Target = target;
            Result = result;
            Comment = comment;
        }
    }

    public class RevisionPromotion : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        public Guid RevisionId { get; private set; }
        public ProjectEnvironmentType Target { get; private set; }
        public Guid ActorMemberId { get; private set; }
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

    public class LocalProjectWorkspace : EntityBase
    {
        public Guid RepositoryId { get; private set; }
        public Guid MemberId { get; private set; }
        public string DeviceName { get; private set; } = string.Empty;
        public Guid? BaseRevisionId { get; private set; }
        public LocalWorkspaceStatus WorkspaceStatus { get; private set; }

        private LocalProjectWorkspace() { }

        public static ServiceResult<LocalProjectWorkspace> Create(Guid repositoryId, Guid memberId, string deviceName)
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

        public ServiceResult Sync(Guid revisionId)
        {
            if (WorkspaceStatus != LocalWorkspaceStatus.Active || revisionId == Guid.Empty)
                return ServiceResult.Failure("Không thể đồng bộ.");
            BaseRevisionId = revisionId; MarkUpdated();
            return ServiceResult.Success();
        }

        public void Revoke() { WorkspaceStatus = LocalWorkspaceStatus.Revoked; MarkUpdated(); }
    }
}