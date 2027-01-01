using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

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
