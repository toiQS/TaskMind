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

    #region project publication - công khai dự án
    /// <summary>Tin công khai dự án. Chỉ lộ mô tả, kỹ năng và tiến độ; không lộ mã nguồn, giá trị hay nhân sự.</summary>
    public class ProjectPublication : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";
        public static readonly TimeSpan MaxLifetime = TimeSpan.FromDays(90);

        public Guid ProjectId { get; private set; }
        [ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;
        /// <summary>null là dự án cá nhân hoặc dự án môn học.</summary>
        public Guid? CompanyId { get; private set; }
        public Guid PublishedByUserId { get; private set; }
        public ProjectVisibility Visibility { get; private set; }
        public string Summary { get; private set; } = string.Empty;
        public List<Guid> SkillIds { get; private set; } = new();
        public DateTime ExpiresAtUtc { get; private set; }
        /// <summary>Chủ sản phẩm cần đồng ý khi dự án làm thuê.</summary>
        public Guid? ProductOwnerCompanyId { get; private set; }
        public bool IsProductOwnerApproved { get; private set; }
        /// <summary>Bị quản trị viên gỡ do báo cáo đúng.</summary>
        public bool IsTakenDown { get; private set; }

        private readonly List<ProjectReport> _reports = new();
        public IReadOnlyCollection<ProjectReport> Reports => _reports.AsReadOnly();

        /// <summary>Cần load Milestones và Requirements.</summary>
        [NotMapped]
        public int ProgressPercent
        {
            get
            {
                var total = Project.Milestones.Sum(m => m.TotalWeight);
                return total == 0 ? 0 : Project.Milestones.Sum(m => m.CompletedWeight) * 100 / total;
            }
        }

        private ProjectPublication() { }

        public static ServiceResult<ProjectPublication> ForCompany(Company company, Guid actorUserId,
            Guid companyProjectId, ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            var project = company?.OwnedOrDevelopedProject(companyProjectId);
            if (project is null || !company!.HasRole(actorUserId, CompanyType.Owner))
                return ServiceResult<ProjectPublication>.Forbidden(Denied);
            if (project.IsTraining)
                return ServiceResult<ProjectPublication>.Failure("Dự án training không được công khai.");
            return Create(project.Project, company.Id, project.ProductOwnerCompanyId, actorUserId,
                visibility, summary, skillIds, expiresAtUtc, nowUtc);
        }

        public static ServiceResult<ProjectPublication> ForPersonal(PersonalProject personal, Guid actorUserId,
            ProjectVisibility visibility, string summary, IReadOnlyCollection<Guid> skillIds,
            DateTime expiresAtUtc, DateTime nowUtc) =>
            personal is null || personal.OwnerUserId != actorUserId
                ? ServiceResult<ProjectPublication>.Forbidden(Denied)
                : Create(personal.Project, null, null, actorUserId, visibility, summary, skillIds, expiresAtUtc, nowUtc);

        /// <summary>Chỉ chính sinh viên được công khai dự án môn học của mình.</summary>
        public static ServiceResult<ProjectPublication> ForSchool(ClassRoom room, SchoolProject schoolProject,
            Guid studentUserId, ProjectVisibility visibility, string summary, IReadOnlyCollection<Guid> skillIds,
            DateTime expiresAtUtc, DateTime nowUtc)
        {
            var isOwner = room is not null && schoolProject is not null && schoolProject.ClassRoomId == room.Id &&
                room.Students.Any(s => s.ClassManagementMemberId == schoolProject.ClassManagementMemberId &&
                    s.ClassManagementMember.SchoolMember.UserId == studentUserId);
            return isOwner
                ? Create(schoolProject!.Project, null, null, studentUserId, visibility, summary, skillIds,
                    expiresAtUtc, nowUtc)
                : ServiceResult<ProjectPublication>.Forbidden(Denied);
        }

        private static ServiceResult<ProjectPublication> Create(Project project, Guid? companyId,
            Guid? productOwnerCompanyId, Guid userId, ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            var publication = new ProjectPublication
            {
                Project = project, ProjectId = project.Id, CompanyId = companyId,
                ProductOwnerCompanyId = productOwnerCompanyId, PublishedByUserId = userId
            };
            var result = publication.Apply(visibility, summary, skillIds, expiresAtUtc, nowUtc);
            return result.IsSuccess
                ? ServiceResult<ProjectPublication>.Success(publication)
                : ServiceResult<ProjectPublication>.Failure(result.Message);
        }

        /// <summary>Sửa hoặc gia hạn. Đặt Private để ẩn tin.</summary>
        public ServiceResult Update(Guid actorUserId, ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            if (actorUserId != PublishedByUserId || IsTakenDown) return ServiceResult.Forbidden(Denied);
            var result = Apply(visibility, summary, skillIds, expiresAtUtc, nowUtc);
            // Đổi nội dung thì chủ sản phẩm phải đồng ý lại
            if (result.IsSuccess) IsProductOwnerApproved = false;
            return result;
        }

        private ServiceResult Apply(ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            if (!Enum.IsDefined(visibility) || string.IsNullOrWhiteSpace(summary))
                return ServiceResult.Failure("Cần chọn mức công khai và nhập mô tả.");
            if (expiresAtUtc <= nowUtc || expiresAtUtc > nowUtc + MaxLifetime)
                return ServiceResult.Failure("Hạn hiển thị phải trong vòng 90 ngày.");
            Visibility = visibility;
            Summary = summary.Trim();
            SkillIds = skillIds?.Distinct().ToList() ?? new();
            ExpiresAtUtc = expiresAtUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult ApproveAsProductOwner(Company client, Guid userId)
        {
            if (client is null || client.Id != ProductOwnerCompanyId || !client.HasRole(userId, CompanyType.Owner))
                return ServiceResult.Forbidden(Denied);
            IsProductOwnerApproved = true;
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <param name="isPartner">Người xem thuộc bên đang có hợp đồng hiệu lực với bên đăng.</param>
        public bool CanView(bool isPartner, DateTime nowUtc) =>
            !IsTakenDown && nowUtc < ExpiresAtUtc &&
            (ProductOwnerCompanyId is null || IsProductOwnerApproved) &&
            (Visibility == ProjectVisibility.Public || (Visibility == ProjectVisibility.Partners && isPartner));

        public ServiceResult Report(User reporter, ProjectReportReason reason, string detail)
        {
            if (reporter is not { Status: EntityStatus.Active }) return ServiceResult.Forbidden(Denied);
            if (!Enum.IsDefined(reason) || string.IsNullOrWhiteSpace(detail))
                return ServiceResult.Failure("Cần chọn lý do và mô tả cụ thể.");
            if (_reports.Any(r => r.ReporterUserId == reporter.Id && r.IsUpheld is null))
                return ServiceResult.Conflict("Bạn đã có báo cáo đang chờ xử lý.");
            _reports.Add(ProjectReport.Create(Id, reporter.Id, reason, detail.Trim()));
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult ResolveReport(Admin admin, Guid reportId, bool upheld)
        {
            if (admin is not { Status: EntityStatus.Active }) return ServiceResult.Forbidden(Denied);
            var report = _reports.FirstOrDefault(r => r.Id == reportId);
            if (report is null || report.IsUpheld is not null)
                return ServiceResult.Conflict("Báo cáo không tồn tại hoặc đã xử lý.");
            report.Resolve(upheld);
            if (upheld) IsTakenDown = true;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    public class ProjectReport : EntityBase
    {
        public Guid PublicationId { get; private set; }
        public Guid ReporterUserId { get; private set; }
        public ProjectReportReason Reason { get; private set; }
        public string Detail { get; private set; } = string.Empty;
        /// <summary>null là đang chờ xử lý.</summary>
        public bool? IsUpheld { get; private set; }

        private ProjectReport() { }

        internal static ProjectReport Create(Guid publicationId, Guid reporterId, ProjectReportReason reason,
            string detail) =>
            new() { PublicationId = publicationId, ReporterUserId = reporterId, Reason = reason, Detail = detail };

        internal void Resolve(bool upheld) { IsUpheld = upheld; MarkUpdated(); }
    }
    #endregion

    #region project staffing - yêu cầu trao đổi nhân sự
    /// <summary>Hồ sơ ẩn danh mà bên xin người được xem.</summary>
    public sealed record ProjectStaffCandidate(Guid OfferId, Guid CompanyId, SkillLevel Level, ProjectStaffOfferStatus Progress);

    public class ProjectStaffRequest : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid CompanyId { get; private set; }
        public Guid CompanyProjectId { get; private set; }
        public ProjectRole Role { get; private set; }
        public Guid SkillId { get; private set; }
        public SkillLevel MinLevel { get; private set; }
        public int Headcount { get; private set; }
        public DateTime StartsAtUtc { get; private set; }
        public DateTime EndsAtUtc { get; private set; }
        public DateTime ReplyByUtc { get; private set; }
        public ProjectVisibility Visibility { get; private set; }
        public bool IsClosed { get; private set; }

        private readonly List<ProjectStaffOffer> _offers = new();
        public IReadOnlyCollection<ProjectStaffOffer> Offers => _offers.AsReadOnly();

        private ProjectStaffRequest() { }

        private bool IsOpen(DateTime nowUtc) => !IsClosed && nowUtc < ReplyByUtc;

        public static ServiceResult<ProjectStaffRequest> Create(Company company, Guid actorUserId,
            Guid companyProjectId, ProjectRole role, Skill skill, SkillLevel minLevel, int headcount,
            DateTime startsAtUtc, DateTime endsAtUtc, DateTime replyByUtc, ProjectVisibility visibility,
            DateTime nowUtc)
        {
            var project = company?.OwnedOrDevelopedProject(companyProjectId);
            if (project is null || !company!.CanManageProjects(actorUserId))
                return ServiceResult<ProjectStaffRequest>.Forbidden(Denied);
            if (project.IsTraining || role is ProjectRole.None or ProjectRole.Owner || !Enum.IsDefined(role) ||
                skill is not { IsApproved: true, Status: EntityStatus.Active } || !Enum.IsDefined(minLevel) ||
                headcount < 1 || replyByUtc <= nowUtc || endsAtUtc <= startsAtUtc || endsAtUtc <= replyByUtc ||
                visibility is not (ProjectVisibility.Partners or ProjectVisibility.Public))
                return ServiceResult<ProjectStaffRequest>.Failure("Thông tin yêu cầu nhân sự không hợp lệ.");

            return ServiceResult<ProjectStaffRequest>.Success(new ProjectStaffRequest
            {
                CompanyId = company.Id, CompanyProjectId = companyProjectId, Role = role, SkillId = skill.Id,
                MinLevel = minLevel, Headcount = headcount, StartsAtUtc = startsAtUtc, EndsAtUtc = endsAtUtc,
                ReplyByUtc = replyByUtc, Visibility = visibility
            });
        }

        public bool CanView(bool isPartner, DateTime nowUtc) =>
            IsOpen(nowUtc) && (Visibility == ProjectVisibility.Public || isPartner);

        /// <summary>HR bên cho mượn đề cử; nhân viên phải đồng ý thì bên xin người mới thấy.</summary>
        public ServiceResult<ProjectStaffOffer> Offer(Company provider, Guid actorUserId, User employee,
            bool isPartner, DateTime nowUtc)
        {
            if (provider is null || provider.Id == CompanyId || !provider.CanManageHr(actorUserId) ||
                !CanView(isPartner, nowUtc))
                return ServiceResult<ProjectStaffOffer>.Forbidden(Denied);
            var skill = employee?.Skills.FirstOrDefault(s => s.SkillId == SkillId);
            if (skill is null || !provider.IsWorkingMember(employee!.Id) || skill.Level.GetRank() < MinLevel.GetRank())
                return ServiceResult<ProjectStaffOffer>.Failure("Nhân viên không đáp ứng yêu cầu.");
            if (_offers.Any(o => o.UserId == employee.Id))
                return ServiceResult<ProjectStaffOffer>.Conflict("Nhân viên đã được đề cử.");

            var offer = ProjectStaffOffer.Create(Id, provider.Id, employee.Id, skill.Level);
            _offers.Add(offer);
            MarkUpdated();
            return ServiceResult<ProjectStaffOffer>.Success(offer);
        }

        public ServiceResult RespondAsEmployee(Guid userId, bool agree)
        {
            var offer = _offers.FirstOrDefault(o => o.UserId == userId);
            if (offer is null || IsClosed) return ServiceResult.Forbidden(Denied);
            return offer.Move(ProjectStaffOfferStatus.AwaitingEmployee,
                agree ? ProjectStaffOfferStatus.Submitted : ProjectStaffOfferStatus.Declined);
        }

        public IReadOnlyList<ProjectStaffCandidate> Candidates(Company company, Guid actorUserId) =>
            company?.Id == CompanyId && company.CanManageProjects(actorUserId)
                ? _offers.Where(o => o.Progress is ProjectStaffOfferStatus.Submitted or ProjectStaffOfferStatus.Accepted)
                    .Select(o => new ProjectStaffCandidate(o.Id, o.CompanyId, o.Level, o.Progress)).ToList()
                : Array.Empty<ProjectStaffCandidate>();

        public ServiceResult Decide(Company company, Guid actorUserId, Guid offerId, bool accept)
        {
            var offer = _offers.FirstOrDefault(o => o.Id == offerId);
            if (company?.Id != CompanyId || !company.CanManageProjects(actorUserId) || offer is null || IsClosed)
                return ServiceResult.Forbidden(Denied);
            if (accept && _offers.Count(o => o.Progress == ProjectStaffOfferStatus.Accepted) >= Headcount)
                return ServiceResult.Conflict("Đã đủ số người.");
            var result = offer.Move(ProjectStaffOfferStatus.Submitted,
                accept ? ProjectStaffOfferStatus.Accepted : ProjectStaffOfferStatus.Rejected);
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        /// <summary>Sau khi ký hợp đồng kinh tế có khoản nhân lực, chuyển sang quy trình cho mượn.</summary>
        public ServiceResult<Secondment> ProposeSecondment(Guid offerId, EconomicContract contract, Guid itemId,
            Company provider, Guid actorUserId, IEnumerable<Secondment> existing, DateTime nowUtc)
        {
            var offer = _offers.FirstOrDefault(o => o.Id == offerId);
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (offer is not { Progress: ProjectStaffOfferStatus.Accepted } || provider?.Id != offer.CompanyId ||
                item?.ReferenceId != offer.UserId ||
                (contract!.CompanyAId != CompanyId && contract.CompanyBId != CompanyId))
                return ServiceResult<Secondment>.Failure("Đề cử và hợp đồng không khớp.");
            return Secondment.Propose(contract, itemId, provider, actorUserId, EndsAtUtc, existing, nowUtc);
        }

        public ServiceResult Close(Company company, Guid actorUserId)
        {
            if (company?.Id != CompanyId || !company.CanManageProjects(actorUserId))
                return ServiceResult.Forbidden(Denied);
            IsClosed = true;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    public class ProjectStaffOffer : EntityBase
    {
        public Guid RequestId { get; private set; }
        public Guid CompanyId { get; private set; }
        public Guid UserId { get; private set; }
        public SkillLevel Level { get; private set; }
        public ProjectStaffOfferStatus Progress { get; private set; }

        private ProjectStaffOffer() { }

        internal static ProjectStaffOffer Create(Guid requestId, Guid companyId, Guid userId, SkillLevel level) =>
            new() { RequestId = requestId, CompanyId = companyId, UserId = userId, Level = level };

        internal ServiceResult Move(ProjectStaffOfferStatus from, ProjectStaffOfferStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái đề cử không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion
}
