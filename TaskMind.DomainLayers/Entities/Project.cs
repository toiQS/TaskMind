using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{

    #region project
    public class Project : EntityBase
    {
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public ProjectStatus ProjectStatus { get; private set; }
        private readonly List<ProjectMilestone> _milestones = new();
        public IReadOnlyCollection<ProjectMilestone> Milestones => _milestones.AsReadOnly();

        private Project() { }
        private Project(string title, string description)
        {
            Title = title;
            Description = description;
            ProjectStatus = ProjectStatus.Pending;
        }

        internal static ServiceResult<Project> Create(string title, string description)
        {
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên dự án không được để trống.");
            return ServiceResult<Project>.Success(new Project(title, description));
        }

        internal ServiceResult<Project> ChangeStatus(ProjectStatus status)
        {
            var allowed = (ProjectStatus, status) switch
            {
                (ProjectStatus.Pending, ProjectStatus.InProgress or ProjectStatus.Cancelled) => true,
                (ProjectStatus.InProgress, ProjectStatus.Paused or ProjectStatus.Completed or ProjectStatus.Cancelled) => true,
                (ProjectStatus.Paused, ProjectStatus.InProgress or ProjectStatus.Cancelled) => true,
                _ => false
            };
            if (!allowed) return ServiceResult<Project>.Failure("Không thể chuyển sang trạng thái này.");
            ProjectStatus = status; MarkUpdated();
            return ServiceResult<Project>.Success(this);
        }

        internal ServiceResult<Project> AddMilestone(string title, DateTimeOffset? dueAtUtc)
        {
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return ServiceResult<Project>.Failure("Dự án đã kết thúc.");
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên mốc không được để trống.");
            _milestones.Add(new ProjectMilestone(Id, title.Trim(), dueAtUtc)); MarkUpdated();
            return ServiceResult<Project>.Success(this);
        }

        internal ServiceResult<Project> UpdateDetails(string title, string description)
        {
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return ServiceResult<Project>.Failure("Không thể cập nhật dự án đã kết thúc.");
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Project>.Failure("Tên dự án không được để trống.");
            Title = title.Trim();
            Description = description?.Trim() ?? string.Empty; MarkUpdated();
            return ServiceResult<Project>.Success(this);
        }


    }
    #endregion

    #region milestone
    public class ProjectMilestone : EntityBase
    {
        public Guid ProjectId { get; private set; }
        [ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;
        public string Title { get; private set; } = string.Empty;
        public DateTimeOffset? DueAtUtc { get; private set; }

        private readonly List<ProjectMilestoneRequirement> _requirements = new();
        public IReadOnlyCollection<ProjectMilestoneRequirement> Requirements => _requirements.AsReadOnly();

        public int TotalWeight => _requirements.Sum(item => item.Weight);
        public int CompletedWeight => _requirements.Where(item => item.IsCompleted).Sum(item => item.Weight);
        public int ProgressPercent => TotalWeight == 0
            ? 0
            : (int)Math.Round(CompletedWeight * 100d / TotalWeight, MidpointRounding.AwayFromZero);

        private ProjectMilestone() { }
        internal ProjectMilestone(Guid projectId, string title, DateTimeOffset? dueAtUtc)
        {
            ProjectId = projectId;
            Title = title;
            DueAtUtc = dueAtUtc;
        }

        internal ServiceResult<ProjectMilestone> AddRequirement(string title, int weight, Skill? technology = null)
        {
            if (string.IsNullOrWhiteSpace(title) || weight is < 1 or > 100)
                return ServiceResult<ProjectMilestone>.Failure("Cần tiêu đề và trọng số từ 1 đến 100.");
            if (technology is not null && (!technology.IsApproved || technology.Status != EntityStatus.Active ||
                technology.ParentSkillId is null))
                return ServiceResult<ProjectMilestone>.Failure("Công nghệ phải là nhánh kỹ năng đã duyệt.");
            _requirements.Add(new ProjectMilestoneRequirement(Id, title.Trim(), weight, technology?.Id)); MarkUpdated();
            return ServiceResult<ProjectMilestone>.Success(this);
        }

    }
    #endregion

    #region miles requirement
    public sealed class ProjectMilestoneRequirement : EntityBase
    {
        public Guid MilestoneId { get; private set; }
        [ForeignKey(nameof(MilestoneId))]
        public ProjectMilestone Milestone { get; private set; } = null!;
        public string Title { get; private set; } = string.Empty;
        public int Weight { get; private set; }
        public Guid? AssigneeMemberId { get; private set; }
        /// <summary>Nhánh công nghệ dùng cho yêu cầu này.</summary>
        public Guid? SkillId { get; private set; }
        public bool IsCompleted { get; private set; }

        private ProjectMilestoneRequirement() { }
        internal ProjectMilestoneRequirement(Guid milestoneId, string title, int weight, Guid? skillId = null)
        {
            SkillId = skillId;
            MilestoneId = milestoneId;
            Title = title;
            Weight = weight;
        }

        internal ServiceResult Assign(Guid memberId)
        {
            if (memberId == Guid.Empty || IsCompleted)
                return ServiceResult.Failure("Không thể giao yêu cầu này.");
            AssigneeMemberId = memberId; MarkUpdated();
            return ServiceResult.Success();
        }

        internal ServiceResult Complete()
        {
            if (IsCompleted) return ServiceResult.Conflict("Yêu cầu đã hoàn thành.");
            IsCompleted = true; MarkUpdated();
            return ServiceResult.Success();
        }

    }
    #endregion

    #region repository
    /// <summary>Kho của một dự án. Mọi thay đổi Dev/Test/Product đều đi qua đây.</summary>
    public class ProjectRepository : EntityBase
    {
        public Guid CompanyProjectId { get; private set; }
        [ForeignKey(nameof(CompanyProjectId))]
        public CompanyProject CompanyProject { get; private set; } = null!;
        public ProjectStorageProvider StorageProvider { get; private set; }
        public string StorageRootRef { get; private set; } = string.Empty;

        private readonly List<ProjectEnvironment> _environments = new();
        public IReadOnlyCollection<ProjectEnvironment> Environments => _environments.AsReadOnly();
        private readonly List<RevisionPromotion> _history = new();
        public IReadOnlyCollection<RevisionPromotion> History => _history.AsReadOnly();

        private readonly List<LocalProjectWorkspace> _workspaces = new();
        public IReadOnlyCollection<LocalProjectWorkspace> Workspaces => _workspaces.AsReadOnly();

        private ProjectRepository() { }

        internal ServiceResult<LocalProjectWorkspace> RegisterWorkspace(CompanyProjectMember member, string deviceName)
        {
            var name = deviceName?.Trim() ?? string.Empty;
            if (_workspaces.Any(w => w.MemberId == member.Id && w.DeviceName == name && w.WorkspaceStatus == LocalWorkspaceStatus.Active))
                return ServiceResult<LocalProjectWorkspace>.Conflict("Thiết bị đã được đăng ký.");
            var created = LocalProjectWorkspace.Create(Id, member.Id, name);
            if (created.IsSuccess && created.Data is not null) _workspaces.Add(created.Data);
            return created;
        }

        internal static ServiceResult<ProjectRepository> Create(Guid companyProjectId, ProjectStorageProvider provider, string rootRef)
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

        /// <param name="expectedParentId">Commit Dev mà người viết đang dựa vào (null nếu là commit đầu).</param>
        internal ServiceResult<ProjectRevision> Commit(CompanyProjectMember author, Guid? expectedParentId,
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

        /// <summary>
        /// Test cần TechnicalLeader; Product cần cả QaQc và ProjectManager.
        /// Owner chỉ duyệt thay vị trí không có ai (ngoài người viết) đảm nhận.
        /// </summary>
        internal ServiceResult Review(ProjectRevision revision, CompanyProjectMember reviewer,
            IReadOnlyCollection<CompanyProjectMember> projectMembers,
            ProjectEnvironmentType target, RevisionReviewResult result, string? comment)
        {
            if (revision is null || revision.RepositoryId != Id || revision.IsRedacted)
                return ServiceResult.Failure("Commit không hợp lệ.");
            if (target is not (ProjectEnvironmentType.Test or ProjectEnvironmentType.Product) || !Enum.IsDefined(result))
                return ServiceResult.Failure("Yêu cầu duyệt không hợp lệ.");
            if (!IsMember(reviewer) || reviewer.Id == revision.AuthorMemberId)
                return ServiceResult.Forbidden("Bạn không có quyền duyệt commit này.");
            if (target == ProjectEnvironmentType.Product && Env(ProjectEnvironmentType.Test).CurrentRevisionId != revision.Id)
                return ServiceResult.Failure("Commit phải đang ở Test mới được duyệt lên Product.");

            var positions = ProjectRevision.RequiredRoles(target).Where(role =>
                reviewer.Role == role ||
                (reviewer.Role == ProjectRole.Owner && !projectMembers.Any(m =>
                    m.IsActive && m.Role == role && m.Id != revision.AuthorMemberId))).ToArray();
            if (positions.Length == 0)
                return ServiceResult.Forbidden("Vị trí của bạn không được duyệt bước này.");
            return revision.AddReview(reviewer, positions, target, result, comment);
        }

        internal ServiceResult Promote(ProjectRevision revision, ProjectEnvironmentType target, CompanyProjectMember actor)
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
        internal ServiceResult Rollback(ProjectRevision revision, CompanyProjectMember actor)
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
    #endregion

    #region enviroment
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
    #endregion

    #region file
    public sealed record RevisionFile(string Path, string StorageObjectRef, string ContentHash, long Size)
    {
        public bool IsValid =>
            !string.IsNullOrWhiteSpace(Path) && !Path.StartsWith('/') && !Path.Contains(':') && !Path.Contains('\\') &&
            !Path.Split('/').Any(s => s is "" or "." or "..") &&
            !string.IsNullOrWhiteSpace(StorageObjectRef) && Size >= 0 &&
            ContentHash is { Length: 64 } && ContentHash.All(Uri.IsHexDigit);
    }
    #endregion

    #region revision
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
    #endregion

    #region review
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
    #endregion

    #region promotion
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
    #endregion

    #region workspace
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
    #endregion

    public class WorkspaceSyncLog : EntityBase
    {
        public Guid WorkspaceId { get; private set; }
        public Guid RevisionId { get; private set; }
        public DateTime SyncedAtUtc { get; private set; }

        private WorkspaceSyncLog() { }

        internal static WorkspaceSyncLog Create(Guid workspaceId, Guid revisionId, DateTime syncedAtUtc) =>
            new() { WorkspaceId = workspaceId, RevisionId = revisionId, SyncedAtUtc = syncedAtUtc };
    }
}
